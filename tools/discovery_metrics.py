#!/usr/bin/env python3
"""Collect GitHub discovery metrics for Kore Live (stdlib only).

Reads GITHUB_TOKEN (or --token) and queries the repository, Release asset
downloads and Traffic endpoints (views, clones, referrers, paths). Output is
JSON by default so monthly reports can be archived and compared.
"""

from __future__ import annotations

import argparse
import json
import os
import sys
import time
import urllib.error
import urllib.request
from typing import Any


def get_json(url: str, token: str | None, retries: int = 5) -> dict[str, Any]:
    headers = {"User-Agent": "kore-live-metrics", "Accept": "application/vnd.github+json"}
    if token:
        headers["Authorization"] = "Bearer " + token
    last = None
    for attempt in range(1, retries + 1):
        try:
            req = urllib.request.Request(url, headers=headers)
            with urllib.request.urlopen(req, timeout=30) as response:
                return json.load(response)
        except urllib.error.HTTPError as exc:
            body = exc.read().decode("utf-8", "replace")[:300]
            if exc.code in (403, 404, 429, 500, 502, 503, 504) and attempt < retries:
                last = f"HTTP {exc.code}: {body}"
                time.sleep(min(8, attempt * 1.5))
                continue
            return {"error": f"HTTP {exc.code}", "detail": body}
        except Exception as exc:  # network flake/proxy reset
            last = f"{type(exc).__name__}: {exc}"
            if attempt < retries:
                time.sleep(min(8, attempt * 1.5))
    return {"error": "request failed", "detail": str(last)}


def collect(repo: str, token: str | None) -> dict[str, Any]:
    api = "https://api.github.com"
    info = get_json(f"{api}/repos/{repo}", token)
    releases_raw = get_json(f"{api}/repos/{repo}/releases?per_page=5", token)
    releases = []
    total_downloads = 0
    if isinstance(releases_raw, list):
        for release in releases_raw:
            assets = []
            for asset in release.get("assets", []):
                count = int(asset.get("download_count") or 0)
                total_downloads += count
                assets.append({"name": asset.get("name"), "download_count": count, "size": asset.get("size")})
            releases.append({
                "tag": release.get("tag_name"),
                "name": release.get("name"),
                "published_at": release.get("published_at"),
                "assets": assets,
            })
    views = get_json(f"{api}/repos/{repo}/traffic/views?per=day", token)
    clones = get_json(f"{api}/repos/{repo}/traffic/clones?per=day", token)
    referrers = get_json(f"{api}/repos/{repo}/traffic/popular/referrers", token)
    paths = get_json(f"{api}/repos/{repo}/traffic/popular/paths", token)
    return {
        "repo": repo,
        "collected_at": time.strftime("%Y-%m-%dT%H:%M:%S%z"),
        "repository": {
            "stars": info.get("stargazers_count"),
            "forks": info.get("forks_count"),
            "watchers": info.get("subscribers_count"),
            "open_issues": info.get("open_issues_count"),
            "pushed_at": info.get("pushed_at"),
            "size_kb": info.get("size"),
            **({"error": info.get("error"), "detail": info.get("detail")} if "error" in info else {}),
        },
        "releases": releases,
        "release_downloads_total": total_downloads,
        "traffic": {
            "views": {"count": views.get("count"), "uniques": views.get("uniques"), "window": "last 14 days", **({"error": views.get("error"), "detail": views.get("detail")} if "error" in views else {})},
            "clones": {"count": clones.get("count"), "uniques": clones.get("uniques"), "window": "last 14 days", **({"error": clones.get("error"), "detail": clones.get("detail")} if "error" in clones else {})},
            "referrers": referrers if isinstance(referrers, list) else {"error": referrers.get("error"), "detail": referrers.get("detail")},
            "popular_paths": paths if isinstance(paths, list) else {"error": paths.get("error"), "detail": paths.get("detail")},
        },
    }


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description="Collect Kore Live GitHub discovery metrics")
    parser.add_argument("--repo", default="tuoerye/kore-live")
    parser.add_argument("--token", default=os.environ.get("GITHUB_TOKEN"))
    parser.add_argument("--text", action="store_true", help="Print a short text summary instead of JSON")
    args = parser.parse_args(argv)
    data = collect(args.repo, args.token)
    if args.text:
        repo = data["repository"]
        print(f"Repository {data['repo']} @ {data['collected_at']}")
        print(f"Stars={repo.get('stars')} Forks={repo.get('forks')} Watchers={repo.get('watchers')} OpenIssues={repo.get('open_issues')}")
        print(f"Release downloads (all listed assets): {data['release_downloads_total']}")
        for release in data["releases"]:
            assets = ", ".join(f"{a['name']}={a['download_count']}" for a in release["assets"])
            print(f"  {release['tag']}: {assets}")
        traffic = data["traffic"]
        for key in ("views", "clones"):
            item = traffic[key]
            if "error" in item:
                print(f"{key}: unavailable ({item['error']}: {item.get('detail', '')[:120]})")
            else:
                print(f"{key} (14d): count={item.get('count')} uniques={item.get('uniques')}")
        for label, key in (("top referrers", "referrers"), ("top paths", "popular_paths")):
            items = traffic[key]
            if isinstance(items, list):
                print(f"{label}:")
                for row in items[:5]:
                    print(f"  {row.get('referrer') or row.get('path')}: {row.get('count')} views / {row.get('uniques')} uniques")
            else:
                print(f"{label}: unavailable ({items.get('error')})")
    else:
        print(json.dumps(data, ensure_ascii=False, indent=2))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
