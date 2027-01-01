#!/usr/bin/env bash
# 发布 Avalonia 第二客户端（ADR-012）：自包含单文件产物，用户机器无需安装 .NET。
# 用法：scripts/publish-avalonia.sh [osx-arm64|osx-x64|win-x64|win-x86]（默认当前 macOS 架构）
# 说明：.NET SDK 支持交叉发布，Windows 产物可在 macOS 上出；macOS 产物只能在 macOS 上出。
set -euo pipefail

ROOT="$(cd "$(dirname "$0")/.." && pwd)"
PROJECT="$ROOT/wms-client-avalonia/WmsClient/WmsClient.csproj"
RID="${1:-$(uname -m | sed 's/aarch64/osx-arm64/;s/x86_64/osx-x64/')}"

case "$RID" in
  osx-*)  [[ "$(uname)" == "Darwin" ]] || { echo "macOS 产物（$RID）需在 macOS 上构建" >&2; exit 1; } ;;
  win-*|linux-*) ;;
  *) echo "未知 RID: $RID（可选 osx-arm64 / osx-x64 / win-x64 / win-x86）" >&2; exit 1 ;;
esac

VERSION="$(grep -m1 '<Version>' "$PROJECT" | sed -E 's/.*<Version>(.*)<\/Version>.*/\1/')"
OUT="$ROOT/wms-client-avalonia/publish/WmsClient-$VERSION-$RID"

dotnet publish "$PROJECT" -c Release -r "$RID" --self-contained true \
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true \
  -p:Version="$VERSION" -o "$OUT"

echo
echo "产物目录：$OUT"
ls -lh "$OUT" | sed 's/^/  /'
