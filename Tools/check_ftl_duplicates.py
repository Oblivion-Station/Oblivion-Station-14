#!/usr/bin/env python3
# SPDX-License-Identifier: AGPL-3.0-or-later
"""
Valida o contrato das chaves Fluent que entraram em disputa no sync da PR #13.

O servidor nao quebra build nem teste quando uma chave Fluent e duplicada:
ele so registra "[ERRO] loc: For id:... already exist entry" e descarta uma
das definicoes. No sync da PR #13 o Blood Cult do Trauma e o do WhiteDream
definiam 23 chaves iguais em en-US, e um culto passou a mostrar o texto do
outro. A PR #19 separou os namespaces com o prefixo "wd-" no lado WhiteDream.

Este script falha em tres casos:

1. Duplicatas: a mesma chave definida mais de uma vez no mesmo idioma.
2. Referencia orfa: uma chave em disputa (namespace "wd-*" ou as 15 chaves
   renomeadas da PR #19) e usada no codigo/prototipos mas nao existe em
   en-US ou pt-BR. Inclui referencias YAML sem aspas e prefixos dinamicos
   dos dois lados (ex.: "wd-blood-cult-condition-{...}" e
   "blood-cult-condition-{...}").
3. Assimetria "wd-*": a chave existe em um idioma mas nao no outro.

Nao checamos TODA chave usada em Loc.GetString: ~83 referencias literais
dependem de chaves do engine ou de prefixos dinamicos, e ~2900 chaves ainda
nao tem traducao pt-BR. Uma regra global produziria falsos positivos e o
check deixaria de ser util. O escopo aqui e o namespace que foi migrado.
"""

import re
import sys
from collections import defaultdict
from pathlib import Path

LOCALE_ROOT = Path("Resources/Locale")
PROTO_ROOT = Path("Resources/Prototypes")
# Mensagens (chave) e termos (-chave) de nivel superior. Atributos e
# continuacoes comecam com espaco e nao entram.
DEFINITION = re.compile(r"^\ufeff?(-?[A-Za-z][A-Za-z0-9_-]*)[ \t]*=")
# Strings literais em .cs e o prefixo literal de interpolacoes
# (ex.: $"wd-blood-cult-condition-{...}").
LITERAL = re.compile(r'"([A-Za-z][A-Za-z0-9_-]*)"')
INTERPOLATED = re.compile(r'\$"([A-Za-z][A-Za-z0-9_-]*)\{')
# Escalar YAML: name: chave, description: 'chave', - name: "chave", etc.
# Sem isto, referencias sem aspas como "name: wd-objective-issuer-blood-cult"
# passam despercebidas e o check de orfas nao ve a chave.
YAML_SCALAR = re.compile(
    r"^\s*(?:-\s*)?[A-Za-z_][\w.-]*:\s*(['\"]?)([A-Za-z][A-Za-z0-9_-]*)\1"
    r"\s*(?:#.*)?$"
)

# As 15 chaves divergentes renomeadas na PR #19. O lado WhiteDream passou a
# usar "wd-<chave>"; o lado Trauma ficou com a chave sem prefixo. As duas
# formas precisam existir nos dois idiomas para nao haver fallback para
# ingles no servidor pt-BR.
DISPUTED_KEYS = frozenset({
    "alerts-blood-cult-empowered-desc",
    "blood-cult-condition-draw",
    "blood-cult-condition-failure",
    "blood-cult-condition-win",
    "blood-cult-role-briefing-short",
    "blood-cultists-list-start",
    "cult-rending-drawing-finished",
    "cult-rending-started",
    "cult-rune-cant-draw",
    "objective-issuer-blood-cult",
    "pylon-placement-another-pylon-nearby",
    "pylon-toggle-off",
    "pylon-toggle-on",
    "timed-factory-cooldown",
    "verb-categories-blood-cult",
})
WD_PREFIX = "wd-"


def definitions(language: Path) -> dict[str, list[str]]:
    found: dict[str, list[str]] = defaultdict(list)
    for path in sorted(language.rglob("*.ftl")):
        if not path.is_file():
            continue
        text = path.read_text(encoding="utf-8")
        for number, line in enumerate(text.split("\n"), 1):
            match = DEFINITION.match(line)
            if match:
                found[match.group(1)].append(
                    f"{path.relative_to(LOCALE_ROOT)}:{number}"
                )
    return found


def source_files() -> list[Path]:
    files = [p for p in Path(".").glob("Content*/**/*.cs") if p.is_file()]
    files += [p for p in PROTO_ROOT.rglob("*.yml") if p.is_file()]
    return sorted(files)


def in_scope(key: str) -> bool:
    return key.startswith(WD_PREFIX) or key in DISPUTED_KEYS


def dynamic_prefix(prefix: str) -> bool:
    # Prefixos "wd-*" sempre; prefixos sem prefixo apenas quando as chaves
    # concretas pertencem ao conjunto em disputa (ex.: blood-cult-condition-).
    return prefix.startswith(WD_PREFIX) or any(
        key.startswith(prefix) for key in DISPUTED_KEYS
    )


def expected_dynamic_keys(prefix: str) -> list[str]:
    """Sufixos conhecidos, derivados das 15 chaves em disputa.

    Exige cada condicao individualmente: aceitar "qualquer chave com o
    prefixo" deixaria passar a remocao de apenas "-win" de ambos os idiomas.
    """
    if prefix.startswith(WD_PREFIX):
        base = prefix[len(WD_PREFIX):]
        return [
            prefix + key[len(base):]
            for key in sorted(DISPUTED_KEYS)
            if key.startswith(base)
        ]
    return [key for key in sorted(DISPUTED_KEYS) if key.startswith(prefix)]


def references() -> tuple[dict[str, list[str]], dict[str, list[str]]]:
    """Separa referencias literais de prefixos dinamicos, com localizacao."""
    literals: dict[str, list[str]] = defaultdict(list)
    dynamic: dict[str, list[str]] = defaultdict(list)
    for path in source_files():
        for number, line in enumerate(
            path.read_text(encoding="utf-8", errors="replace").split("\n"), 1
        ):
            where = f"{path}:{number}"
            patterns = [LITERAL] if path.suffix == ".cs" else [YAML_SCALAR]
            for pattern in patterns:
                for match in pattern.finditer(line):
                    key = match.group(2) if pattern is YAML_SCALAR else match.group(1)
                    if in_scope(key):
                        literals[key].append(where)
            for match in INTERPOLATED.finditer(line):
                prefix = match.group(1)
                if dynamic_prefix(prefix):
                    dynamic[prefix].append(where)
    return literals, dynamic


def error(file: str, line: int | None, title: str, message: str) -> None:
    location = f" file={file},line={line}" if line else f" file={file}"
    print(f"::error{location},title={title}::{message}")


def split_place(place: str) -> tuple[str, int | None]:
    file, _, tail = place.rpartition(":")
    return (file, int(tail)) if tail.isdigit() else (place, None)


def main() -> int:
    if not LOCALE_ROOT.is_dir():
        print(f"::error file={LOCALE_ROOT}::Diretorio de locale nao encontrado")
        return 1

    failed = False
    languages = {
        language.name: definitions(language)
        for language in sorted(LOCALE_ROOT.iterdir())
        if language.is_dir()
    }

    # 1. Duplicatas no mesmo idioma (comportamento original).
    for language, found in sorted(languages.items()):
        for key, places in sorted(found.items()):
            if len(places) > 1:
                failed = True
                for place in places:
                    file, line = split_place(place)
                    error(
                        str(LOCALE_ROOT / file),
                        line,
                        "Chave Fluent duplicada",
                        f"'{key}' tambem esta em "
                        f"{', '.join(p for p in places if p != place)}",
                    )

    en = languages.get("en-US", {})
    pt = languages.get("pt-BR", {})
    if not en or not pt:
        print("::error::Idiomas en-US e pt-BR sao obrigatorios")
        return 1

    # 2. Referencias em disputa precisam resolver nos dois idiomas.
    literals, dynamic = references()
    for key, places in sorted(literals.items()):
        for language, found in (("en-US", en), ("pt-BR", pt)):
            if key not in found:
                failed = True
                for place in places:
                    file, line = split_place(place)
                    error(
                        file,
                        line,
                        f"Chave Fluent ausente em {language}",
                        f"'{key}' e usada no codigo/prototipos mas nao "
                        f"esta definida em {language}",
                    )

    for prefix, places in sorted(dynamic.items()):
        expected = expected_dynamic_keys(prefix)
        if expected:
            for key in expected:
                for language, found in (("en-US", en), ("pt-BR", pt)):
                    if key not in found:
                        failed = True
                        for place in places:
                            file, line = split_place(place)
                            error(
                                file,
                                line,
                                f"Chave dinamica ausente em {language}",
                                f"'{key}' (construida por '{prefix}{{...}}') "
                                f"nao esta definida em {language}",
                            )
        else:
            for language, found in (("en-US", en), ("pt-BR", pt)):
                if not any(key.startswith(prefix) for key in found):
                    failed = True
                    for place in places:
                        file, line = split_place(place)
                        error(
                            file,
                            line,
                            f"Prefixo Fluent ausente em {language}",
                            f"nenhuma chave comecando com '{prefix}' existe "
                            f"em {language}",
                        )

    # 3. Simetria do namespace criado pela PR #19.
    for key in sorted(set(en) | set(pt)):
        if not key.startswith(WD_PREFIX):
            continue
        for language, found, other, other_name in (
            ("en-US", en, pt, "pt-BR"),
            ("pt-BR", pt, en, "en-US"),
        ):
            if key in found and key not in other:
                failed = True
                place = found[key][0]
                file, line = split_place(place)
                error(
                    str(LOCALE_ROOT / file),
                    line,
                    f"Chave wd- sem equivalente em {other_name}",
                    f"'{key}' existe em {language} mas nao em {other_name}",
                )

    if not failed:
        print("Nenhuma chave Fluent duplicada ou orfa.")
    return 1 if failed else 0


if __name__ == "__main__":
    sys.exit(main())
