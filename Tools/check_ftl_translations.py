#!/usr/bin/env python3
# SPDX-License-Identifier: AGPL-3.0-or-later
"""
Confere as traduções contra o en-US (canônico).

Para cada mensagem de um idioma (pt-BR, zh-CN, es-ES, ru-RU...):
- a chave existe em algum .ftl do en-US (senão é órfã: renomeada ou removida no upstream);
- chaves { } e seletores estão balanceados e todo seletor tem variante padrão (*[...]) (erro);
- variáveis ({ $x }) que a mensagem en-US não usa são listadas como aviso: o código pode passar
  argumentos que o texto em inglês ignora, então só servem de pista.

Uso: Tools/check_ftl_translations.py [idioma ...]   (padrão: todos menos en-US)
Sai com 1 se achar erro de estrutura. Órfãs e variáveis são avisos.
"""

import re
import sys
from pathlib import Path

ROOT = Path("Resources/Locale")
CANON = "en-US"
DEF = re.compile(r"^﻿?(-?[A-Za-z][A-Za-z0-9_-]*)[ \t]*=(.*)$")
VAR = re.compile(r"\{\s*\$([A-Za-z][A-Za-z0-9_-]*)")


def messages(lang: Path) -> dict[str, tuple[str, str]]:
    """chave -> (texto completo da mensagem, arquivo:linha)"""
    out: dict[str, tuple[str, str]] = {}
    for path in sorted(lang.rglob("*.ftl")):
        if not path.is_file():
            continue
        lines = path.read_text(encoding="utf-8").split("\n")
        i = 0
        while i < len(lines):
            m = DEF.match(lines[i])
            if not m:
                i += 1
                continue
            body = [m.group(2)]
            start = i + 1
            i += 1
            # Continuação: linha indentada, ou '}', '[' e '*[' na coluna 0 dentro de um seletor (o Linguini aceita).
            cont = lambda l: l.startswith((" ", "\t", "}", "[", "*["))
            while i < len(lines) and (cont(lines[i]) or lines[i].strip() == "") and not DEF.match(lines[i]):
                if lines[i].strip() == "" and (i + 1 >= len(lines) or not cont(lines[i + 1])):
                    break
                body.append(lines[i])
                i += 1
            out[m.group(1)] = ("\n".join(body), f"{path}:{start}")
    return out


def strip_string_literals(text: str) -> str:
    """Tira os literais "..." em posição de expressão: { "->" }, { "{" },
    FUNC("x") e argumento nomeado (a: "x"). Aspas no texto de uma variante
    (*[other] 5") e fora de placeables são texto comum e ficam."""
    out: list[str] = []
    depth = 0
    last = ""  # último caractere não branco já emitido
    i = 0
    while i < len(text):
        ch = text[i]
        if depth > 0 and ch == '"' and last in ("{", "(", ",", ":"):
            i += 1
            while i < len(text) and text[i] != '"':
                i += 2 if text[i] == "\\" else 1
            i += 1
            out.append('""')
            last = '"'
            continue
        if ch == "{":
            depth += 1
        elif ch == "}" and depth > 0:
            depth -= 1
        out.append(ch)
        if not ch.isspace():
            last = ch
        i += 1
    return "".join(out)


def structure_errors(text: str) -> list[str]:
    text = strip_string_literals(text)
    errors = []
    depth = 0
    for ch in text:
        if ch == "{":
            depth += 1
        elif ch == "}":
            depth -= 1
            if depth < 0:
                errors.append("'}' sem '{'")
                depth = 0
    if depth:
        errors.append("'{' sem '}'")
    errors.extend(selector_errors(text))
    return errors


def selector_errors(text: str) -> list[str]:
    """Cada seletor { $x -> ... } precisa da própria variante padrão *[...].

    Para cada placeable, tira os placeables internos (que são checados à parte)
    e procura '*[' só no nível dele."""
    errors = []
    stack: list[int] = []
    for i, ch in enumerate(text):
        if ch == "{":
            stack.append(i)
        elif ch == "}" and stack:
            start = stack.pop()
            body = text[start + 1:i]
            # remove placeables internos
            flat, depth = [], 0
            for c in body:
                if c == "{":
                    depth += 1
                elif c == "}":
                    depth -= 1
                elif depth == 0:
                    flat.append(c)
            flat = "".join(flat)
            if "->" in flat and "*[" not in flat:
                errors.append("seletor sem variante padrão *[...]")
    return errors


def main(argv: list[str]) -> int:
    canon = messages(ROOT / CANON)
    langs = argv or sorted(p.name for p in ROOT.iterdir() if p.is_dir() and p.name != CANON)
    failed = False
    for lang in langs:
        orphans = 0
        variable_hints = 0
        for key, (text, where) in messages(ROOT / lang).items():
            problems = structure_errors(text)
            if key not in canon:
                orphans += 1
            elif set(VAR.findall(text)) - set(VAR.findall(canon[key][0])):
                variable_hints += 1
            for problem in problems:
                failed = True
                file, line = where.rsplit(":", 1)
                print(f"::error file={file},line={line},title=Tradução {lang}::{key}: {problem}")
        print(f"{lang}: {orphans} chaves sem par no en-US, {variable_hints} com variáveis que o en-US não usa (avisos)")
    return 1 if failed else 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
