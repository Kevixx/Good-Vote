#!/usr/bin/env bash
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
TARGET="${1:-all}"

run_frontend() {
  echo "=== Running Frontend tests with coverage ==="
  (
    cd "$ROOT_DIR/Frontend"
    npm run test:coverage
  )
  echo "Frontend HTML coverage report: $ROOT_DIR/Frontend/coverage/goodvote-frontend/index.html"
}

run_backend() {
  echo "=== Running Backend tests with coverage ==="
  if [ -d "$HOME/.local/share/dotnetup/dotnet" ]; then
    export DOTNET_ROOT="$HOME/.local/share/dotnetup/dotnet"
    export PATH="$DOTNET_ROOT:$HOME/.dotnet/tools:$PATH"
  elif [ -d "$HOME/.dotnet" ]; then
    export DOTNET_ROOT="$HOME/.dotnet"
    export PATH="$DOTNET_ROOT:$HOME/.dotnet/tools:$PATH"
  fi

  if ! dotnet --list-sdks 2>/dev/null | grep -qE '^(10|11)\.'; then
    echo "Error: .NET 10+ SDK is required to build and test Backend.Tests." >&2
    exit 1
  fi

  rm -rf "$ROOT_DIR/Backend.Tests/TestResults" "$ROOT_DIR/Backend.Tests/CoverageReport"

  dotnet test "$ROOT_DIR/Backend.Tests/Backend.Tests.csproj" \
    --configuration Release \
    --collect:"XPlat Code Coverage" \
    --settings "$ROOT_DIR/Backend.Tests/coverlet.runsettings" \
    --results-directory "$ROOT_DIR/Backend.Tests/TestResults"

  if command -v reportgenerator >/dev/null 2>&1; then
    reportgenerator \
      -reports:"$ROOT_DIR/Backend.Tests/TestResults/**/coverage.cobertura.xml" \
      -targetdir:"$ROOT_DIR/Backend.Tests/CoverageReport" \
      -reporttypes:"Html;TextSummary"
    cat "$ROOT_DIR/Backend.Tests/CoverageReport/Summary.txt"
    echo "Backend HTML coverage report: $ROOT_DIR/Backend.Tests/CoverageReport/index.html"
  else
    echo "Cobertura XML generated under: $ROOT_DIR/Backend.Tests/TestResults/"
    echo "Tip: Install HTML report generator with: dotnet tool install -g dotnet-reportgenerator-globaltool"
  fi
}

case "$TARGET" in
  frontend) run_frontend ;;
  backend)  run_backend ;;
  all)
    run_frontend
    run_backend
    ;;
  *)
    echo "Usage: $0 [all|frontend|backend]" >&2
    exit 1
    ;;
esac
