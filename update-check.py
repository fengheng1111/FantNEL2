#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
对比本地 publish 目录与远端 portable 更新清单，找出 SHA256 不匹配的文件，
并将本地不匹配文件复制到 update 目录（保持相对路径）。
"""

import concurrent.futures
import hashlib
import json
import os
import shutil
import sys
import urllib.request

API_URL = "http://110.42.70.32:13423/api/v1/fantnel/update/portable"
PUBLISH_DIR = "/Users/fengheng/Documents/project/FantNEL2/FantNEL2/FantNEL2.Desktop/bin/Release/net10.0/publish"
UPDATE_DIR = "/Users/fengheng/Documents/project/FantNEL2/update"


def sha256_of(path):
    h = hashlib.sha256()
    with open(path, "rb") as f:
        for chunk in iter(lambda: f.read(1024 * 1024), b""):
            h.update(chunk)
    return h.hexdigest()


def fetch_manifest():
    req = urllib.request.Request(API_URL, headers={"Accept": "application/json"})
    with urllib.request.urlopen(req, timeout=60) as resp:
        body = json.loads(resp.read().decode("utf-8"))
    if body.get("code") != 1 or not body.get("data"):
        raise RuntimeError("接口返回异常: {}".format(body.get("message")))
    return body["data"]


def main():
    if not os.path.isdir(PUBLISH_DIR):
        print("publish 目录不存在: {}".format(PUBLISH_DIR))
        return 1

    print("获取远端更新清单: {}".format(API_URL))
    manifest = fetch_manifest()
    print("远端文件数: {}".format(len(manifest)))

    # 本地文件哈希缓存
    local_files = []
    for root, _, files in os.walk(PUBLISH_DIR):
        for name in files:
            full = os.path.join(root, name)
            rel = os.path.relpath(full, PUBLISH_DIR).replace("\\", "/")
            local_files.append((rel, full))
    local_map = dict(local_files)

    hashes = {}
    with concurrent.futures.ThreadPoolExecutor(max_workers=min(16, (os.cpu_count() or 4) * 2)) as pool:
        futures = {pool.submit(sha256_of, full): rel for rel, full in local_files}
        for fut in concurrent.futures.as_completed(futures):
            hashes[futures[fut]] = fut.result()

    remote_paths = set()
    mismatched = []  # (path, reason)
    for item in manifest:
        rel = item["path"].replace("\\", "/")
        remote_paths.add(rel)
        if rel not in local_map:
            mismatched.append((rel, "本地缺失"))
            continue
        if hashes.get(rel) != item["sha256"].lower():
            mismatched.append((rel, "SHA256 不一致"))

    extras = sorted(p for p in local_map if p not in remote_paths)

    print("\n========== 不匹配文件 ({}) ==========".format(len(mismatched)))
    for rel, reason in mismatched:
        print("  {:<12} {}".format(reason, rel))

    if extras:
        print("\n========== 本地额外文件（远端清单中无，未复制） ({}) ==========".format(len(extras)))
        for rel in extras:
            print("  {}".format(rel))

    # 复制不匹配的本地文件到 update 目录
    copied = 0
    if mismatched:
        os.makedirs(UPDATE_DIR, exist_ok=True)
        for rel, _ in mismatched:
            src = local_map.get(rel)
            if src is None:
                continue  # 本地缺失，无文件可复制
            dst = os.path.join(UPDATE_DIR, *rel.split("/"))
            os.makedirs(os.path.dirname(dst), exist_ok=True)
            shutil.copy2(src, dst)
            copied += 1

    print("\n已复制 {} 个不匹配文件到: {}".format(copied, UPDATE_DIR))
    print("统计: 远端 {} 个 / 本地 {} 个 / 匹配 {} 个 / 不匹配 {} 个".format(
        len(manifest), len(local_files), len(manifest) - len(mismatched), len(mismatched)))
    return 0


if __name__ == "__main__":
    sys.exit(main())
