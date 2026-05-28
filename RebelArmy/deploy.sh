#!/bin/bash
# RebelArmy 构建并部署到游戏目录
set -e

PROJECT_DIR="D:/Project/bannerlord-mod/RebelArmy"
GAME_MODULES="E:/Program Files (x86)/Steam/steamapps/common/Mount & Blade II Bannerlord/Modules"
MOD_NAME="RebelArmy"

echo "=== 编译 $MOD_NAME ==="
cd "$PROJECT_DIR"
dotnet build -c Release

echo ""
echo "=== 部署到游戏 Modules 目录 ==="
mkdir -p "$GAME_MODULES/$MOD_NAME/bin/Win64_Shipping_Client"
cp "$PROJECT_DIR/_Module/SubModule.xml" "$GAME_MODULES/$MOD_NAME/SubModule.xml"
cp "$PROJECT_DIR/bin/Win64_Shipping_Client/$MOD_NAME.dll" "$GAME_MODULES/$MOD_NAME/bin/Win64_Shipping_Client/$MOD_NAME.dll"

echo "部署完成: $GAME_MODULES/$MOD_NAME"
