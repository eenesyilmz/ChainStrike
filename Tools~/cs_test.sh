#!/bin/bash
# Sync Chain Strike sources into the test copy, rebuild scenes + Linux player, run the automatic level test.
set -u
SRC=/opt/unity/projects/ChainStrike
T=/opt/unity/projects/ChainStrike_test
L=/opt/unity/cs-testbuild.log
R=/opt/unity/cs-autotest.txt

rsync -a --delete "$SRC/Assets/ChainStrike/" "$T/Assets/ChainStrike/" --exclude Scenes --exclude 'Scenes.meta'

CHAINSTRIKE_BUILD=/opt/unity/build/ChainStrike/ChainStrike.x86_64 XDG_CACHE_HOME=/opt/unity/cache UPM_CACHE_ROOT=/opt/unity/upm-cache TMPDIR=/opt/unity/tmp \
  /opt/unity/editors/6000.0.85f2/Editor/Unity -batchmode -quit -projectPath "$T" \
  -executeMethod ChainStrike.EditorTools.LevelBuilder.BuildForTest -logFile "$L"
echo "build exit=$?"
grep -E "error CS" "$L" | sed -E 's/.*Assets\//Assets\//' | sort -u | head -15
grep -E "player build" "$L" | head -2

rm -f "$R"
timeout 600 /opt/unity/build/ChainStrike/ChainStrike.x86_64 -batchmode -nographics -logFile /opt/unity/cs-player.log -chainstrike-autotest "$R" >/dev/null 2>&1
echo "test exit=$?"
cat "$R"
grep -E "Exception" /opt/unity/cs-player.log | sort | uniq -c | head -8
