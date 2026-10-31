#!/usr/bin/env bash
# Runs inside the deployed SpecSuite image (same digest as the specsuite-demo
# Container App) as an Azure Container Apps Job. SpecSuite does all the work:
#   1. SpecForge analyze   legacy/      -> spec/        (same flags SpecTinker uses)
#   2. SpecSmith V5 build  spec/        -> modernized/  (same V5 path SpecTinker uses)
# Results are pushed to the `specsuite-run` branch every few minutes and at the end.
# Env: GH_TOKEN, REPO (owner/name), STAGES (forge,smith), WORK (persistent dir), RESUME_SMITH=1 to resume V5.
set -uo pipefail
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
STAGES="${STAGES:-forge,smith}"
WORK="${WORK:-/data/specsuite/eshop-legacy-mvc-run}"
BRANCH="${BRANCH:-specsuite-run}"
export HOME="${HOME:-/tmp/specsuite-run}"; mkdir -p "$HOME" "$WORK/logs"
export NODE_OPTIONS="--max-old-space-size=6144"
export FORCE_COLOR=0 DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1
export AZURE_OPENAI_GPT_BASE="${AZURE_OPENAI_GPT_API_BASE:-}"
# The deployed image lacks procps, but SpecSmith V5 runs `ps -axo pid=,pgid=,stat=`
# to confirm killed process groups are quiescent. Provide that exact form from /proc.
if ! command -v ps >/dev/null 2>&1; then
  mkdir -p "$HOME/bin"
  cat > "$HOME/bin/ps" <<'SH'
#!/usr/bin/env bash
[ "$*" = "-axo pid=,pgid=,stat=" ] || { echo "ps shim: unsupported args: $*" >&2; exit 1; }
for f in /proc/[0-9]*/stat; do
  read -r line < "$f" 2>/dev/null || continue
  set -- ${line##*) }
  p="${f#/proc/}"; echo "${p%/stat} $3 $1"
done
SH
  chmod +x "$HOME/bin/ps"; export PATH="$HOME/bin:$PATH"
fi
LOADER_FORGE=/app/specforge/node_modules/tsx/dist/loader.mjs
LOADER_SMITH=/app/specsmith/node_modules/tsx/dist/loader.mjs
REPO_DIR="$WORK/repo"
log() { echo "[$(date -u +%FT%TZ)] $*" | tee -a "$WORK/logs/job.log"; }

git config --global user.name "SpecSuite run (ACA job)"
git config --global user.email "specsuite-run@users.noreply.github.com"
git config --global --add safe.directory '*'
if [ ! -d "$REPO_DIR/.git" ]; then
  git clone -q "https://x-access-token:${GH_TOKEN}@github.com/${REPO}.git" "$REPO_DIR" || { log "clone failed"; exit 2; }
fi
cd "$REPO_DIR"
git remote set-url origin "https://x-access-token:${GH_TOKEN}@github.com/${REPO}.git"
git fetch -q origin
if git ls-remote --exit-code --heads origin "$BRANCH" >/dev/null 2>&1; then git checkout -q -B "$BRANCH" "origin/$BRANCH"; else git checkout -q -B "$BRANCH" origin/main; fi

# mirror <src> <dst> [tar --exclude patterns...]
mirror() {
  local src="$1" dst="$2"; shift 2
  local ex=(); for p in "$@"; do ex+=("--exclude=$p"); done
  rm -rf "$dst"; mkdir -p "$dst"
  tar -C "$src" "${ex[@]}" -cf - . 2>/dev/null | tar -C "$dst" -xf - 2>/dev/null
  find "$dst" -type f -size +20M -delete 2>/dev/null
}
publish() {
  local msg="$1"
  exec 9>"$WORK/.publish.lock"; flock 9
  cd "$REPO_DIR" || { flock -u 9; return; }
  mkdir -p evidence/specsuite-logs
  [ -d "$WORK/spec" ] && mirror "$WORK/spec" spec '.cache' 'node_modules' '*.png'
  if [ -d "$WORK/out" ]; then
    mirror "$WORK/out" modernized 'bin' 'obj' '.specsmith' 'node_modules' '*.db' '*.db-*' '.git' 'TestResults'
    # Keep SpecSmith's own run report/state summaries (small JSON/MD), not its full working state.
    if [ -d "$WORK/out/.specsmith/v5" ]; then
      mkdir -p evidence/specsmith-v5
      find "$WORK/out/.specsmith/v5" -maxdepth 1 -type f \( -name '*.json' -o -name '*.md' \) -size -2M -exec cp {} evidence/specsmith-v5/ \; 2>/dev/null
    fi
  fi
  [ -d "$WORK/delivery" ] && mirror "$WORK/delivery" evidence/specsmith-delivery 'bin' 'obj' 'node_modules'
  for f in "$WORK"/logs/*.log; do tail -c 4000000 "$f" > "evidence/specsuite-logs/$(basename "$f")"; done
  for p in spec modernized evidence; do [ -e "$p" ] && git add -A -f "$p" >/dev/null 2>&1; done
  if ! git diff --cached --quiet; then
    git commit -qm "$msg" && git push -q origin "HEAD:$BRANCH" && log "pushed: $msg" || log "push failed: $msg"
  fi
  flock -u 9
}

( while sleep 900; do publish "SpecSuite progress snapshot $(date -u +%FT%TZ)"; done ) &
SNAP=$!

if [[ "$STAGES" == *forge* ]]; then
  log "SpecForge analyze start"
  rm -rf "$WORK/spec"
  cd /app/specforge
  START=$(date +%s)
  node --import "$LOADER_FORGE" src/index.ts analyze "$REPO_DIR/legacy" -o "$WORK/spec" -v \
    --journey-model behavior --journey-synthesis semantic --concurrency "${FORGE_CONCURRENCY:-4}" \
    --llm-provider azure-openai --llm-model "${SPECFORGE_LLM_MODEL:-gpt-5.4}" > "$WORK/logs/specforge.log" 2>&1
  RC=$?
  log "SpecForge analyze exit=$RC seconds=$(( $(date +%s) - START ))"
  [ $RC -ne 0 ] && tail -n 80 "$WORK/logs/specforge.log"
  echo "{\"stage\":\"specforge\",\"exit\":$RC,\"seconds\":$(( $(date +%s) - START ))}" > "$WORK/logs/specforge-result.json.log"
  publish "SpecForge: specification of legacy/ (exit $RC)"
  if [ $RC -ne 0 ] && [ ! -f "$WORK/spec/spec.yaml" ]; then log "SpecForge failed without a spec"; kill $SNAP; exit 3; fi
fi

if [[ "$STAGES" == *smith* ]]; then
  log "SpecSmith V5 build start"
  mkdir -p "$WORK/smith-ws"
  # Optional operator verification profile: pin the HTTP runtime entry to the web project
  # (SpecSmith cannot infer one when the owner adds extra Exe projects beside it).
  VP_KEY=""
  if [ -n "${RUNTIME_ENTRY:-}" ]; then
    cat > "$WORK/verification-profile.json" <<JSON
{
  "version": 1,
  "runtime": {
    "modality": "http", "paths": ["/health", "/"],
    "capsule": { "version": 1, "isolation": "synthetic-process", "executable": "dotnet", "entry": "${RUNTIME_ENTRY}",
      "args": ["run", "--project", "{entry}", "--no-build", "--no-restore", "--no-launch-profile", "--urls", "http://127.0.0.1:{port}"],
      "cwd": "application", "env": { "ASPNETCORE_ENVIRONMENT": "Development", "DOTNET_CLI_TELEMETRY_OPTOUT": "1" }, "secretEnv": {},
      "ready": { "path": "/health", "status": 200 }, "startupTimeoutMs": 60000, "requestTimeoutMs": 10000,
      "shutdownTimeoutMs": 5000, "scenarioTimeoutMs": 90000, "maxResponseBytes": 2097152,
      "applicationCopy": { "maxBytes": 1073741824, "allowInternalSymlinks": true, "excludePaths": ["node_modules"] } }
  }
}
JSON
    cp "$WORK/verification-profile.json" "$WORK/logs/verification-profile.json.log"
    VP_KEY="\"verificationProfile\": \"$WORK/verification-profile.json\","
  fi
  # Optional operator generation guidance (organization coding standards), fresh runs only.
  GP_KEY=""
  if [ "${GUIDANCE:-0}" = "1" ]; then
    cp "$SCRIPT_DIR/specsmith-guidance.json" "$WORK/generation-guidance.json"
    cp "$WORK/generation-guidance.json" "$WORK/logs/generation-guidance.json.log"
    GP_KEY="\"generationProfile\": \"$WORK/generation-guidance.json\","
  fi
  cat > "$WORK/v5-config.json" <<JSON
{
  $VP_KEY
  $GP_KEY
  "specDir": "$WORK/spec",
  "outputDir": "$WORK/out",
  "target": { "language": "csharp", "framework": "aspnet-core-mvc-razor", "backend": "aspnet-core-mvc", "orm": "ef-core", "database": "sqlite" },
  "rootNamespace": "eShopModernized",
  "goal": "working",
  "bestEffort": true,
  "constructionPolicyVersion": 5,
  "constructionPlanVersion": ${PLAN_VERSION:-2},
  "executionStrategy": "functional-first",
  "llmTransport": "responses",
  "journeyGuidance": "mission",
  "llmProvider": "azure-openai",
  "llmModel": "${SPECSMITH_LLM_MODEL:-gpt-5.4}",
  "specforgeRoot": "/app/specforge",
  "specInputCacheDir": "$WORK/smith-ws/frozen-inputs",
  "deliveryOutputDir": "$WORK/delivery",
  "experimentCatalogDir": "$WORK/smith-ws/experiments",
  "runTimeoutMs": ${RUN_TIMEOUT_MS:-36000000},
  "finalizationReserveMs": 1800000
}
JSON
  cp "$WORK/v5-config.json" "$WORK/logs/v5-config.json.log"
  cd /app/specsmith
  START=$(date +%s)
  if [ "${RESUME_SMITH:-0}" = "1" ] && [ -f "$WORK/out/.specsmith/v5/config.json" ]; then
    echo "{${VP_KEY}\"outputDir\":\"$WORK/out\",\"resume\":true}" > "$WORK/v5-resume.json"
    node --import "$LOADER_SMITH" src/index.ts build "$WORK/spec" -o "$WORK/out" --pipeline v5 --v5-config "$WORK/v5-resume.json" --resume-v5 >> "$WORK/logs/specsmith.log" 2>&1
  else
    rm -rf "$WORK/out" "$WORK/delivery"
    node --import "$LOADER_SMITH" src/index.ts build "$WORK/spec" -o "$WORK/out" --pipeline v5 --v5-config "$WORK/v5-config.json" > "$WORK/logs/specsmith.log" 2>&1
  fi
  RC=$?
  log "SpecSmith V5 exit=$RC seconds=$(( $(date +%s) - START ))"
  echo "{\"stage\":\"specsmith-v5\",\"exit\":$RC,\"seconds\":$(( $(date +%s) - START ))}" > "$WORK/logs/specsmith-result.json.log"
  if [ -d "$WORK/out" ]; then
    cd "$WORK/out"
    { echo "## dotnet build (inside SpecSuite image, after SpecSmith finished)"; dotnet build -nologo 2>&1 | tail -n 60; echo "exit=${PIPESTATUS[0]}"; } > "$WORK/logs/post-dotnet-build.log" 2>&1
  fi
  publish "SpecSmith V5: modernized ASP.NET Core app (exit $RC)"
fi
kill $SNAP 2>/dev/null
publish "SpecSuite run finished"
log "done"
