#!/bin/bash
# Pipeline test on Linux: a fake "game main process" (Node inspector + real Chromium page) vs. the C# core.
# Needs: node + playwright (NODE_PATH), mono-mcs. Not part of the Windows build.
set -e; cd "$(dirname "$0")"
mcs -langversion:5 -r:System.Web.Extensions -r:System.Management -resource:../src/agent.js,agent.js -out:test.exe ../src/Cdp.cs ../src/Native.cs ../src/Core.cs TestMain.cs
rm -f f1 f2 *.log; mkfifo f1 f2
(node --inspect=9229 fake-main.js < f1 > fake.log 2>&1 &); exec 3>f1
for i in $(seq 40); do grep -q READY fake.log && break; sleep .5; done
(mono test.exe < f2 > test.log 2>&1 &); exec 4>f2
for i in $(seq 60); do grep -q WAIT test.log && break; sleep .5; done
cat test.log; echo peek >&3; sleep 1; grep PEEK fake.log
echo >&4; sleep 3; tail -3 test.log; echo peek >&3; sleep 1; grep PEEK fake.log | tail -1; echo >&4; sleep 2; tail -2 test.log; echo quit >&3
