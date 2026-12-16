#!/usr/bin/env python3
"""C# -> code.json (shape from extract.py). Regex based: good enough for this repo's plain syntax."""
import re, os, sys, json
root, out = sys.argv[1], sys.argv[2]
SKIP = ('/obj/', '/bin/', '/wwwroot/')
TYPE = re.compile(r'^(?:public |internal )?(?:(?:sealed|static|abstract|partial|readonly) )*(class|record struct|record|interface|enum|struct)\s+(\w+)(?:<[^>]*>)?\s*(\((?:[^()]|\([^()]*\))*\))?\s*(?::\s*([^{;]+?))?\s*(?:\{|;)', re.M)
def split_args(s):
    parts, d, cur = [], 0, ''
    for ch in s:
        if ch in '<([': d += 1
        if ch in '>)]': d -= 1
        if ch == ',' and d == 0: parts.append(cur.strip()); cur = ''
        else: cur += ch
    if cur.strip(): parts.append(cur.strip())
    return parts
def param(p):
    p = re.sub(r'\s*=.*$', '', p.strip()); p = re.sub(r'^(this|params|ref|out)\s+', '', p)
    m = re.match(r'(.+?)\s+(\w+)$', p)
    return (m.group(2), m.group(1).strip()) if m else (p, '')
def doc_before(lines, i):
    j = i - 1; docs = []
    while j >= 0 and (lines[j].strip().startswith('///') or lines[j].strip().startswith('//') or lines[j].strip().startswith('[')):
        docs.insert(0, lines[j].strip()); j -= 1
    t = ' '.join(re.sub(r'</?[a-z]+[^>]*>', '', d.lstrip('/ ')).strip() for d in docs if d.startswith('///'))
    t = re.sub(r'<see cref="(\w+)"\s*/>', r'\1', t)
    return re.sub(r'\s+', ' ', t).strip().split('. ')[0][:200]
res = {}
for dp, dn, fn in os.walk(root):
    dn[:] = [d for d in dn if d not in ('obj', 'bin', 'wwwroot')]
    for f in sorted(fn):
        if not f.endswith('.cs'): continue
        p = os.path.join(dp, f); rel = os.path.relpath(p, root)
        src = open(p, encoding='utf-8-sig').read()
        lines = src.split('\n')
        classes = []
        # locate top-level type declarations by line, then take body until matching brace
        for m in TYPE.finditer(src):
            kind, name, prim, bases = m.group(1), m.group(2), m.group(3), m.group(4)
            line_no = src[:m.start()].count('\n')
            if lines[line_no][:1] in (' ', '\t'): continue   # nested
            c = {'name': name, 'bases': [b.strip() for b in split_args(bases or '')], 'deco': [], 'fields': [], 'methods': [], 'init': [],
                 'doc': doc_before(lines, line_no)}
            if kind == 'interface': pass
            if prim:
                for a in split_args(prim[1:-1]):
                    n, t = param(a); c['init'].append(f'{n}: {t}')
                    c['fields'].append(f'{n}: {t}')
            # body
            body = ''
            st = src.find('{', m.end() - 1) if src[m.end()-1:m.end()] == '{' else -1
            if st >= 0:
                d = 0; k = st
                while k < len(src):
                    if src[k] == '{': d += 1
                    elif src[k] == '}':
                        d -= 1
                        if d == 0: break
                    k += 1
                body = src[st+1:k]
            if kind == 'enum':
                c['fields'] = [x.strip() for x in re.sub(r'//.*', '', body).replace('\n', ' ').split(',') if x.strip()]
            # split body into members: end at ';' (depth 0) or at the '}' closing a block (depth 0)
            depth = 0; buf = ''; members = []
            for ch in body:
                if ch == '{':
                    if depth == 0: members.append(('block', buf)); buf = ''
                    depth += 1
                elif ch == '}':
                    depth -= 1
                    if depth == 0: buf = ''
                elif depth == 0:
                    buf += ch
                    if ch == ';': members.append(('stmt', buf)); buf = ''
            for how, mem in members:
                mem = re.sub(r'//[^\n]*', '', mem)
                mem = re.sub(r'\[[^\]]*\]', '', mem).strip()
                if not mem or kind == 'enum' or mem.startswith('='): continue
                head = mem.split('=>')[0].strip().rstrip(';').strip()
                head = re.sub(r'\s*=\s*[^=(][^()]*$', '', head) if '(' not in head else head
                private = re.match(r'private\b', head) is not None
                has_mod = re.match(r'(public|internal|private|protected)\b', head) is not None
                if kind != 'interface' and not has_mod:
                    if kind in ('class', 'record', 'struct', 'record struct'): private = True   # default is private
                head_nomod = re.sub(r'^(?:(?:public|internal|private|protected|static|override|virtual|abstract|sealed|readonly|async|required|new|const)\s+)+', '', head)
                asy = 'async' in head.split('(')[0].split()
                ctor = re.match(name + r'\s*\(', head_nomod)
                if ctor:
                    if not c['init']:
                        inner = head_nomod[head_nomod.index('(')+1: head_nomod.rindex(')')]
                        for a in split_args(inner): n, t = param(a); c['init'].append(f'{n}: {t}')
                    continue
                if private and kind != 'interface':
                    continue
                if '(' in head_nomod:
                    mm = re.match(r'(.+?)\s+(\w+)\s*(?:<[^>]*>)?\s*\(', head_nomod)
                    if not mm: continue
                    ret, mn = mm.group(1).strip(), mm.group(2)
                    inner = head_nomod[head_nomod.index('(', mm.end()-1)+1: head_nomod.rindex(')')]
                    a = ', '.join(f'{n}: {t}' for n, t in (param(x) for x in split_args(re.sub(r'\s+', ' ', inner))))
                    c['methods'].append(f"{'async ' if asy else ''}{mn}({a}) -> {ret}")
                else:
                    pm = re.match(r'(.+?)\s+(\w+)$', head_nomod)
                    if pm: c['fields'].append(f'{pm.group(2)}: {pm.group(1).strip()}')
            c['fields'] = list(dict.fromkeys(c['fields']))
            classes.append(c)
        if classes: res[rel] = {'classes': classes, 'funcs': []}
json.dump(res, open(out, 'w'), indent=1)
print(len(res), 'files', sum(len(v['classes']) for v in res.values()), 'classes')
