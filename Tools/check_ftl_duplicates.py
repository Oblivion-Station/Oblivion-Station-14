#!/usr/bin/env python3
# SPDX-License-Identifier: AGPL-3.0-or-later
"""
Falha se uma mesma chave Fluent é definida mais de uma vez no mesmo idioma.

O servidor só registra o erro no log ("For id:... already exist entry") e
descarta uma das definições, então um texto inteiro some do jogo sem quebrar
build nem teste. Aconteceu no sync da PR #13: o Blood Cult do Trauma e o do
WhiteDream definiam 23 chaves iguais.
"""

import re
import sys
from collections import defaultdict
from pathlib import Path

LOCALE_ROOT = Path("Resources/Locale")
# Mensagens (chave) e termos (-chave) de nível superior. Atributos e
# continuações começam com espaço e não entram.
DEFINITION = re.compile(r"^﻿?(-?[A-Za-z][A-Za-z0-9_-]*)[ \t]*=")


def definitions(language: Path) -> dict[str, list[str]]:
    found: dict[str, list[str]] = defaultdict(list)
    for path in sorted(language.rglob("*.ftl")):
        if not path.is_file():
            continue
        text = path.read_text(encoding="utf-8")
        for number, line in enumerate(text.split("\n"), 1):
            match = DEFINITION.match(line)
            if match:
                found[match.group(1)].append(f"{path.relative_to(LOCALE_ROOT)}:{number}")
    return found


def main() -> int:
    failed = False
    for language in sorted(p for p in LOCALE_ROOT.iterdir() if p.is_dir()):
        for key, places in sorted(definitions(language).items()):
            if len(places) > 1:
                failed = True
                for place in places:
                    file, line = place.rsplit(":", 1)
                    print(f"::error file={LOCALE_ROOT / file},line={line},"
                          f"title=Chave Fluent duplicada::'{key}' também está em "
                          f"{', '.join(p for p in places if p != place)}")
    if not failed:
        print("Nenhuma chave Fluent duplicada.")
    return 1 if failed else 0


if __name__ == "__main__":
    sys.exit(main())
