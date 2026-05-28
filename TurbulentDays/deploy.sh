#!/bin/bash
# 乱世已至 Turbulent Days — 编译并部署到游戏 Modules 目录

GAME="E:/Program Files (x86)/Steam/steamapps/common/Mount & Blade II Bannerlord"
MOD_NAME="TurbulentDays"

set -e

echo "=== 编译 $MOD_NAME ==="
cd "$(dirname "$0")"
dotnet build -c Release

echo ""
echo "=== 部署到游戏 Modules ==="
mkdir -p "$GAME/Modules/$MOD_NAME/bin/Win64_Shipping_Client"
cp _Module/SubModule.xml "$GAME/Modules/$MOD_NAME/"
cp bin/Win64_Shipping_Client/$MOD_NAME.dll "$GAME/Modules/$MOD_NAME/bin/Win64_Shipping_Client/"

echo ""
echo "=== 完成 ==="
echo "启动器 Mods 列表中勾选 'Turbulent Days' 即可"
