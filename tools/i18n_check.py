#!/usr/bin/env python3
"""文案表校验（本地与 CI 共用）。

规则：
1. key 不重复；
2. 中文列与英文列都不许为空（这两列由我们维护）；
3. 同一个 key 的中英文占位符集合必须一致，且只允许 {0} {1} 这种形式；
4. 代码里用到的 key 必须在表里存在（按 key 前缀识别，避免误报普通字符串）；
5. 表里有但代码没用到的 key 只给警告（防死文案）；
6. 表以外的 .cs 文件里不许出现中文字符串字面量；
   需要例外时在文件顶部写 `// i18n-ignore-file`，或在行尾写 `// i18n-ignore-line`。

用法：
    python tools/i18n_check.py            # 校验，出错时退出码 1
    python tools/i18n_check.py --quiet    # 只打印错误
"""
import argparse
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, 'src')
TABLE = os.path.join(SRC, 'Crc3d3.Enhance', 'I18n', 'StringTable.cs')
LANG_FILE = os.path.join(SRC, 'Crc3d3.Enhance', 'I18n', 'Lang.cs')

# key 的顶层前缀。新增前缀时这里要同步，否则第 4 条规则会漏检。
KEY_PREFIXES = ('app', 'about', 'cfg', 'key', 'hk', 'game', 'menu', 'lang', 'sys', 'fp', 'fps', 'reason')
KEY_RE = re.compile(r'^(?:' + '|'.join(KEY_PREFIXES) + r')\.[A-Za-z0-9._\-]+$')

ROW_RE = re.compile(
    r'\["([A-Za-z0-9._\-]+)"\]\s*=\s*Row\(\s*"((?:[^"\\]|\\.)*)"\s*,\s*"((?:[^"\\]|\\.)*)"\s*\)',
    re.S)

PLACEHOLDER_RE = re.compile(r'\{(\d+)\}')

ESCAPES = {'n': '\n', 't': '\t', 'r': '\r', '"': '"', '\\': '\\', "'": "'", '0': '\0'}


def unescape(text):
    """还原 C# 常规字符串里的转义，只为比对占位符和空串，不做完整还原。"""
    return re.sub(r'\\(.)', lambda m: ESCAPES.get(m.group(1), m.group(1)), text)


def has_cjk(text):
    for ch in text:
        code = ord(ch)
        if 0x3000 <= code <= 0x9FFF or 0xFF00 <= code <= 0xFFEF:
            return True
    return False


def iter_literals(text):
    """遍历源码里的字符串字面量，跳过注释与字符字面量。返回 (literal, line)。"""
    i = 0
    n = len(text)
    line = 1
    while i < n:
        c = text[i]
        if c == '\n':
            line += 1
            i += 1
            continue
        if c == '/' and i + 1 < n and text[i + 1] == '/':
            j = text.find('\n', i)
            i = n if j < 0 else j
            continue
        if c == '/' and i + 1 < n and text[i + 1] == '*':
            j = text.find('*/', i + 2)
            end = n if j < 0 else j + 2
            line += text.count('\n', i, end)
            i = end
            continue
        if c == "'":
            j = i + 1
            while j < n:
                if text[j] == '\\':
                    j += 2
                    continue
                if text[j] in ("'", '\n'):
                    break
                j += 1
            i = j + 1
            continue

        verbatim = False
        k = i
        while k < n and text[k] in '@$':
            verbatim = verbatim or text[k] == '@'
            k += 1
        if k < n and text[k] == '"':
            start_line = line
            j = k + 1
            buf = []
            while j < n:
                ch = text[j]
                if verbatim:
                    if ch == '"':
                        if j + 1 < n and text[j + 1] == '"':
                            buf.append('"')
                            j += 2
                            continue
                        break
                    if ch == '\n':
                        line += 1
                    buf.append(ch)
                    j += 1
                    continue
                if ch == '\\' and j + 1 < n:
                    buf.append(ESCAPES.get(text[j + 1], text[j + 1]))
                    j += 2
                    continue
                if ch == '"':
                    break
                if ch == '\n':
                    line += 1
                buf.append(ch)
                j += 1
            yield ''.join(buf), start_line
            i = j + 1
            continue
        i += 1


def read_table():
    text = open(TABLE, encoding='utf-8').read()
    rows = {}
    order = []
    duplicates = []
    for match in ROW_RE.finditer(text):
        key = match.group(1)
        if key in rows:
            duplicates.append(key)
        rows[key] = (unescape(match.group(2)), unescape(match.group(3)))
        if key not in order:
            order.append(key)
    return rows, order, duplicates


def check_placeholders(key, zh, en):
    problems = []
    zh_ph = set(PLACEHOLDER_RE.findall(zh))
    en_ph = set(PLACEHOLDER_RE.findall(en))
    if zh_ph != en_ph:
        problems.append('占位符不一致：zh=%s en=%s' % (sorted(zh_ph), sorted(en_ph)))

    for lang, text in (('zh', zh), ('en', en)):
        stripped = text.replace('{{', '').replace('}}', '')
        leftovers = re.findall(r'[{}]', PLACEHOLDER_RE.sub('', stripped))
        if leftovers:
            problems.append('%s 列有非法花括号：%s' % (lang, ''.join(sorted(set(leftovers)))))
    return problems


def check_source_files(table_keys):
    errors = []
    warnings = []
    used = set()

    for dirpath, dirnames, filenames in os.walk(SRC):
        dirnames[:] = [d for d in dirnames if d not in ('bin', 'obj')]
        for name in sorted(filenames):
            if not name.endswith('.cs'):
                continue
            path = os.path.join(dirpath, name)
            rel = os.path.relpath(path, ROOT).replace('\\', '/')
            text = open(path, encoding='utf-8').read()
            ignore_file = 'i18n-ignore-file' in text
            lines = text.split('\n')

            for literal, line in iter_literals(text):
                if literal in table_keys:
                    used.add(literal)
                elif KEY_RE.match(literal):
                    errors.append('%s:%d 代码引用了表里不存在的 key：%s' % (rel, line, literal))

                if not has_cjk(literal) or ignore_file:
                    continue
                if rel.endswith('I18n/StringTable.cs') or rel.endswith('I18n/Lang.cs'):
                    continue
                if 'i18n-ignore-line' in lines[line - 1]:
                    continue
                errors.append('%s:%d 界面/日志里还有硬编码中文：%s' % (rel, line, literal))

    unused = sorted(set(table_keys) - used)
    if unused:
        warnings.append('表里有 %d 个 key 没被引用：%s' % (len(unused), ', '.join(unused)))
    return errors, warnings


def main():
    parser = argparse.ArgumentParser(description='校验 i18n 文案表')
    parser.add_argument('--quiet', action='store_true', help='只打印错误')
    args = parser.parse_args()

    if not os.path.exists(TABLE):
        print('找不到文案表：' + TABLE, file=sys.stderr)
        return 1

    rows, order, duplicates = read_table()
    errors = []
    warnings = []

    for key in duplicates:
        errors.append('重复的 key：' + key)

    for key in order:
        zh, en = rows[key]
        if not zh.strip():
            errors.append('中文列为空：' + key)
        if not en.strip():
            errors.append('英文列为空：' + key)
        for problem in check_placeholders(key, zh, en):
            errors.append('%s：%s' % (key, problem))

    src_errors, src_warnings = check_source_files(set(rows))
    errors.extend(src_errors)
    warnings.extend(src_warnings)

    if not args.quiet:
        print('文案表：%d 个 key，%d 个语言列' % (len(rows), 2))

    for warning in warnings:
        print('[warn] ' + warning, file=sys.stderr)
    for error in errors:
        print('[error] ' + error, file=sys.stderr)

    if errors:
        print('\n校验失败：%d 个错误' % len(errors), file=sys.stderr)
        return 1

    if not args.quiet:
        print('校验通过。')
    return 0


if __name__ == '__main__':
    sys.exit(main())
