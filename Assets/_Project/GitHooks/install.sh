#!/bin/bash

# Change directory to where this script lives
cd "$(dirname $0)"

# Install dotnet-format
dotnet tool install -g dotnet-format

# Install hooks
cp pre-commit ../../../.git/hooks/pre-commit

# Use SSH instead of HTTPS because HTTPS auth seems broken
echo "[url \"ssh://git@github.com\"]" >> ~/.gitconfig
echo "	insteadOf = https://github.com" >> ~/.gitconfig
