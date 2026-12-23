#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
node tests/mock-api.mjs >/tmp/krikbuzz-mock.log 2>&1 & M=$!
npm start >/tmp/krikbuzz-serve.log 2>&1 & A=$!
trap 'kill "$A" "$M" 2>/dev/null || true' EXIT
for i in $(seq 1 40); do if curl -fsS http://localhost:4200/api/health >/dev/null 2>&1; then break; fi; sleep 1; done
npm run test:proxy
