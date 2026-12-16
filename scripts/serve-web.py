#!/usr/bin/env python3
"""Serve the actual Unity build locally; no runtime backend is required."""
import argparse
import functools
import http.server
from pathlib import Path

parser = argparse.ArgumentParser()
parser.add_argument("--port", type=int, default=8080)
args = parser.parse_args()
root = Path(__file__).resolve().parents[1] / "Builds" / "Web"
if not (root / "index.html").exists():
    parser.exit(1, "No Unity build found. Run Pocket Arcade > Build Web in Unity first.\n")
handler = functools.partial(http.server.SimpleHTTPRequestHandler, directory=str(root))
with http.server.ThreadingHTTPServer(("127.0.0.1", args.port), handler) as server:
    print(f"Pocket Arcade: http://localhost:{args.port}", flush=True)
    server.serve_forever()
