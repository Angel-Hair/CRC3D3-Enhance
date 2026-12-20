#!/usr/bin/env python3
"""发行包组装（本地与 CI 共用）。

  python build/package.py --write-build-info      # 构建后写入 dist 的 build-info.json
  python build/package.py --version 0.4.0         # 组装 crc3d3-enhance-0.4.0.zip
  python build/package.py --verify-source         # 校验 dist 的 DLL 是否与 src 一致
  python build/package.py --dry-run               # 只打印将要打包的文件

发行包结构（解压到游戏根目录即可用）：

  BepInEx/plugins/Crc3d3.Enhance/Crc3d3.Enhance.dll
  BepInEx/plugins/Crc3d3.Enhance/build-info.json
  BepInEx/plugins/Crc3d3.Enhance/README.md
  BepInEx/plugins/Crc3d3.Enhance/README.en.md
  BepInEx/plugins/Crc3d3.Enhance/LICENSE
"""
import argparse
import glob
import hashlib
import json
import os
import re
import shutil
import sys
import zipfile

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, 'src')
DIST = os.path.join(ROOT, 'dist')
PLUGIN_NAME = 'Crc3d3.Enhance'
PLUGIN_REL = os.path.join('BepInEx', 'plugins', PLUGIN_NAME)
PLUGIN_INFO = os.path.join(SRC, PLUGIN_NAME, 'PluginInfo.cs')
DLL_NAME = PLUGIN_NAME + '.dll'
PACKAGE_PREFIX = 'crc3d3-enhance'
DOCS = ('README.md', 'README.en.md', 'LICENSE')
ZIP_PREFIX = PLUGIN_REL.replace('\\', '/') + '/'
REQUIRED_ZIP_ENTRIES = [
    ZIP_PREFIX + DLL_NAME,
    ZIP_PREFIX + 'build-info.json',
    ZIP_PREFIX + 'README.md',
    ZIP_PREFIX + 'README.en.md',
    ZIP_PREFIX + 'LICENSE',
]


def read_version():
    src = open(PLUGIN_INFO, encoding='utf-8').read()
    match = re.search(r'Version\s*=\s*"([^"]+)"', src)
    if not match:
        raise SystemExit('读不到 PluginInfo.Version：' + PLUGIN_INFO)
    return match.group(1)


def source_hash():
    files = []
    for dirpath, dirnames, filenames in os.walk(SRC):
        dirnames[:] = [d for d in dirnames if d not in ('bin', 'obj')]
        for name in filenames:
            if name.endswith(('.cs', '.csproj')):
                full = os.path.join(dirpath, name)
                files.append((os.path.relpath(full, ROOT).replace('\\', '/'), full))

    digest = hashlib.sha256()
    for rel, full in sorted(files):
        digest.update(rel.encode('utf-8'))
        digest.update(b'\0')
        with open(full, 'rb') as handle:
            # 统一按 LF 计算哈希：仓库入库/CI 检出是 LF，Windows 工作区可能是 CRLF，
            # 不能因为换行符让同一份源码在本地和 CI 算出不同的哈希。
            digest.update(handle.read().replace(b'\r\n', b'\n'))
        digest.update(b'\0')
    return digest.hexdigest()


def build_info_path():
    return os.path.join(DIST, PLUGIN_REL, 'build-info.json')


def write_build_info():
    info = {
        'version': read_version(),
        'sourceSha256': source_hash(),
    }
    path = build_info_path()
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, 'w', encoding='utf-8', newline='\n') as handle:
        json.dump(info, handle, ensure_ascii=False, indent=2)
        handle.write('\n')
    print('build-info ->', path)
    print('  version    ', info['version'])
    print('  sourceSha256', info['sourceSha256'])
    return info


def verify_source():
    """校验 dist 里的 DLL 是不是由当前 src 编出来的。

    CI 没有游戏程序集，编不了 DLL，所以用源码哈希比对入库的产物：
    改了 src 却忘了重新构建并提交 dist 时，这里会失败。
    """
    path = build_info_path()
    if not os.path.exists(path):
        print('缺少 dist 的 build-info.json；先跑 build/build.ps1', file=sys.stderr)
        return 1

    info = json.load(open(path, encoding='utf-8'))
    actual = source_hash()
    if info.get('sourceSha256') != actual:
        print('dist 里的 DLL 与当前 src 不一致：', file=sys.stderr)
        print('  build-info:', info.get('sourceSha256'), file=sys.stderr)
        print('  当前 src  :', actual, file=sys.stderr)
        print('请重新运行 build/build.ps1 并提交 dist。', file=sys.stderr)
        return 1

    version = read_version()
    if info.get('version') != version:
        print('dist 的 build-info 版本与 PluginInfo 不一致：%s != %s' % (info.get('version'), version),
              file=sys.stderr)
        return 1

    print('source hash OK:', actual)
    print('version OK     :', version)
    return 0


def stage_files(version, stage):
    if os.path.exists(stage):
        shutil.rmtree(stage)
    plugin_dir = os.path.join(stage, PLUGIN_REL)
    os.makedirs(plugin_dir, exist_ok=True)

    dll = os.path.join(DIST, PLUGIN_REL, DLL_NAME)
    if not os.path.exists(dll):
        raise SystemExit('发行包缺少文件：' + dll)
    shutil.copy2(dll, os.path.join(plugin_dir, DLL_NAME))

    info = build_info_path()
    if not os.path.exists(info):
        raise SystemExit('发行包缺少文件：' + info)
    shutil.copy2(info, os.path.join(plugin_dir, 'build-info.json'))

    for name in DOCS:
        source = os.path.join(ROOT, name)
        if not os.path.exists(source):
            raise SystemExit('发行包缺少文件：' + source)
        shutil.copy2(source, os.path.join(plugin_dir, name))

    print('staged -> %s (version %s)' % (stage, version))
    return stage


def make_zip(stage, out_zip):
    """zip 根目录就是游戏根目录：BepInEx/plugins/... 直接铺开，没有外层文件夹。"""
    os.makedirs(os.path.dirname(out_zip) or '.', exist_ok=True)
    if os.path.exists(out_zip):
        os.remove(out_zip)
    with zipfile.ZipFile(out_zip, 'w', zipfile.ZIP_DEFLATED) as archive:
        for dirpath, _dirnames, filenames in os.walk(stage):
            for name in sorted(filenames):
                full = os.path.join(dirpath, name)
                rel = os.path.relpath(full, stage)
                archive.write(full, rel.replace('\\', '/'))
    print('zip ->', out_zip, os.path.getsize(out_zip), 'bytes')
    return out_zip


def verify_zip(path=None):
    """校验发行包：解压到游戏根目录后能直接生效。"""
    if path is None:
        candidates = sorted(glob.glob(os.path.join(ROOT, PACKAGE_PREFIX + '-*.zip')))
        if not candidates:
            print('找不到发行包；先跑 python build/package.py --out .', file=sys.stderr)
            return 1
        path = candidates[-1]

    with zipfile.ZipFile(path) as archive:
        names = archive.namelist()

    problems = []
    for required in REQUIRED_ZIP_ENTRIES:
        if required not in names:
            problems.append('缺少条目：' + required)
    for name in names:
        if name.startswith('/') or '\\' in name:
            problems.append('路径不合法：' + name)
        if not name.startswith('BepInEx/'):
            problems.append('解压后不会落进游戏根目录：' + name)

    if problems:
        for problem in problems:
            print('[error] ' + problem, file=sys.stderr)
        return 1

    print('zip OK: %s (%d entries)' % (path, len(names)))
    return 0


def main():
    parser = argparse.ArgumentParser(description='CRC3D3 Enhance 发行包')
    parser.add_argument('--version', default=None)
    parser.add_argument('--out', default=ROOT, help='zip 输出目录')
    parser.add_argument('--stage', default=os.path.join(ROOT, 'build', 'gen', 'package'))
    parser.add_argument('--write-build-info', action='store_true')
    parser.add_argument('--verify-source', action='store_true')
    parser.add_argument('--verify-zip', nargs='?', const='', default=None,
                        help='校验发行包（可给路径，默认取最新的 crc3d3-enhance-*.zip）')
    parser.add_argument('--dry-run', action='store_true')
    args = parser.parse_args()

    if args.write_build_info:
        write_build_info()
        return 0
    if args.verify_source:
        return verify_source()
    if args.verify_zip is not None:
        return verify_zip(args.verify_zip or None)

    version = args.version or read_version()
    name = '%s-%s' % (PACKAGE_PREFIX, version)
    stage = os.path.join(args.stage, name)

    stage_files(version, stage)
    out_zip = os.path.join(args.out, name + '.zip')

    if args.dry_run:
        for dirpath, _dirnames, filenames in os.walk(stage):
            for entry in sorted(filenames):
                full = os.path.join(dirpath, entry)
                print(os.path.relpath(full, os.path.dirname(stage)).replace('\\', '/'))
        print('(dry-run) 未生成 zip')
        return 0

    make_zip(stage, out_zip)
    return 0


if __name__ == '__main__':
    sys.exit(main())
