# Prompt — Minilinguagem ZELA + validador em C# (Projeto A3 – Teoria da Computação e Compiladores)

> Copie tudo abaixo desta linha e cole na ferramenta de IA (Claude Code, Copilot, ChatGPT etc.) junto com o repositório do CidadeAtivaApi.

---

## Papel e objetivo

Você é um engenheiro de software experiente em C#/.NET e em teoria de linguagens formais. Sua tarefa é criar, **do zero e de forma completa**, a minilinguagem **ZELA** e um **validador de linha de comando em C# (.NET 10)** que verifica se um arquivo de texto está escrito corretamente nessa linguagem. O trabalho é o Projeto A3 da unidade curricular *Teoria da Computação e Compiladores* e precisa cumprir **todos** os requisitos listados abaixo. Não execute os comandos da linguagem, não crie interface gráfica nem animação: o programa apenas **valida** a escrita e a organização do arquivo.

## Contexto (conecta com o projeto existente)

O grupo já tem a **CidadeAtivaApi**, uma Web API em .NET 10 (ASP.NET Core + EF Core + SQLite + JWT) em que cidadãos registram problemas urbanos (buracos, iluminação, enchentes, calçadas, lixo) e um painel administrativo acompanha os chamados. A entidade principal se chama `ProblamasUrbano` (o erro de digitação é proposital e **não deve ser corrigido**), com os enums:

- `TipoProblema`: Buraco, Iluminacao, Enchente, Calcada, Lixo, Outro
- `StatusProblema`: Aberto, EmAndamento, Resolvido

A ZELA nasce desse contexto: é a linguagem usada pela **equipe de zeladoria da prefeitura** para escrever o **roteiro de uma ronda de campo** — por quais pontos da cidade a equipe passa, que tipo de problema vistoria, quantas fotos registra e qual status atribui ao chamado. Os valores fixos da linguagem reutilizam os enums da API, mas o validador é um **projeto separado (console)** e **não deve alterar nada da API**.

## 1. Definição da linguagem ZELA

**Nome:** ZELA (Zeladoria Urbana).
**Finalidade (parágrafo para o README):** a ZELA descreve, em instruções sequenciais, o roteiro de uma ronda de vistoria de problemas urbanos registrados no CidadeAtiva. É usada por coordenadores e fiscais da zeladoria municipal para planejar deslocamentos entre pontos da cidade, vistorias por tipo de problema, registro fotográfico e atualização do status dos chamados, inclusive repetindo trechos da ronda (por exemplo, passar várias vezes por uma rua com vários buracos).

### Delimitadores
| Palavra | Posição |
|---|---|
| `INICIO_RONDA` | única, na primeira linha não vazia |
| `FIM_RONDA` | única, na última linha não vazia |

### Ações (exatamente quatro)
| Comando | Finalidade | Argumentos exigidos | Exemplo válido |
|---|---|---|---|
| `IR` | Deslocar a equipe até um ponto da cidade | 1 — `ponto` (identificador) | `IR BARREIRO` |
| `VISTORIAR` | Vistoriar um problema de um tipo em um ponto | 2 — `tipo` (opção fixa) e `ponto` (identificador) | `VISTORIAR BURACO RUA_A12` |
| `FOTOGRAFAR` | Registrar fotos do local | 1 — `quantidade` (inteiro positivo) | `FOTOGRAFAR 4` |
| `ATUALIZAR` | Atribuir status ao chamado vistoriado | 1 — `status` (opção fixa) | `ATUALIZAR EM_ANDAMENTO` |

- Opções fixas de `tipo`: `BURACO`, `ILUMINACAO`, `ENCHENTE`, `CALCADA`, `LIXO`, `OUTRO`.
- Opções fixas de `status`: `ABERTO`, `EM_ANDAMENTO`, `RESOLVIDO`.

### Repetição (não conta como ação)
| Comando | Finalidade | Argumentos | Exemplo |
|---|---|---|---|
| `REPETIR` | Abre um bloco que se repete n vezes | 1 — `vezes` (inteiro positivo) | `REPETIR 3` |
| `FIM_REPETIR` | Fecha o bloco aberto mais recente | nenhum | `FIM_REPETIR` |

Blocos podem ser consecutivos e aninhados, **sem limite fixo de níveis no código**.

### Padrões léxicos
- **Inteiro positivo:** sem sinal, sem parte decimal, sem zeros à esquerda (aceita `1`, `12`, `305`; rejeita `0`, `007`, `-3`, `+3`, `3.5`, `3a`, vazio).
  Expressão regular: `^[1-9][0-9]*$`
- **Identificador:** primeira posição obrigatoriamente uma letra maiúscula A–Z; demais posições letras A–Z, algarismos 0–9 ou sublinhado `_` (aceita `BARREIRO`, `RUA_A12`, `P1`, `X`; rejeita `1RUA`, `_RUA`, `rua`, `RUA-1`, `PRAÇA`, vazio).
  Expressão regular: `^[A-Z][A-Z0-9_]*$`
- Observação: um identificador lexicamente válido que coincide com uma palavra reservada (ex.: `IR LIXO`) é aceito — a verificação é apenas de escrita. Documente essa decisão no README.

### Convenções obrigatórias
1. Um comando por linha; argumentos separados por um ou mais espaços (aceite também tabulação). Linhas vazias e indentação são ignoradas, **mas a numeração original das linhas é preservada**.
2. Palavras de comando em maiúsculas e sem acentos (`ir`, `Ir` ou `REPETÍR` são comandos desconhecidos).
3. `INICIO_RONDA` e `FIM_RONDA` aparecem uma única vez, na primeira e na última linha não vazia; todo o resto fica entre eles.
4. O programa precisa de pelo menos uma ação, e **cada bloco `REPETIR` também** — uma ação dentro de um bloco interno conta para o bloco externo.
5. Sem comentários, textos entre aspas, variáveis, cálculos ou condicionais. Argumento além do previsto é erro.

### Exemplo de programa válido (com aninhamento)
```
INICIO_RONDA
IR BARREIRO
REPETIR 3
    VISTORIAR BURACO RUA_A12
    REPETIR 2
        FOTOGRAFAR 4
    FIM_REPETIR
    ATUALIZAR EM_ANDAMENTO
FIM_REPETIR
IR CENTRO
VISTORIAR ILUMINACAO PRACA_7
ATUALIZAR RESOLVIDO
FIM_RONDA
```

## 2. Implementação do validador em C#

### Estrutura esperada
```
ZelaValidador/
├── ZelaValidador.sln
├── src/ZelaValidador/              # console app .NET 10
│   ├── Program.cs                  # leitura de argumentos, saída e exit code
│   ├── Lexico/Padroes.cs           # as duas Regex (número e identificador) e listas fixas
│   ├── Sintaxe/Comando.cs          # tabela de comandos: nome, aridade, tipo de cada argumento
│   ├── Sintaxe/Validador.cs        # análise linha a linha + pilha
│   ├── Sintaxe/RegistroBloco.cs    # item da pilha (linha de abertura, contém ação?)
│   └── Sintaxe/ResultadoValidacao.cs
├── tests/ZelaValidador.Tests/      # xUnit: um teste por arquivo de exemplo
├── exemplos/                       # os arquivos .zela de teste
├── jflap/numero_inteiro.jff
├── jflap/identificador.jff
├── executar_testes.sh / .ps1       # roda o validador em todos os exemplos
└── README.md
```

### Regras de implementação
1. **Leitura:** `File.ReadAllLines` (UTF-8); a linha `i` do array corresponde à linha `i + 1` do arquivo. Nunca remova linhas vazias antes de numerar.
2. **Tokenização:** `linha.Trim()`; se vazia, ignore; senão divida com `Regex.Split(texto, @"[ \t]+")`. O primeiro token é o comando; os demais, argumentos.
3. **Expressões regulares em C#:** declare como `static readonly Regex` com `RegexOptions.CultureInvariant` e **use classes explícitas `[0-9]` e `[A-Z]`** — em .NET, `\d` aceita dígitos Unicode (ex.: árabes) e quebraria a correspondência com o AFD. Ancore com `^...$` (ou `\A...\z`) para validar o argumento **inteiro**, não um trecho. Comente no código a relação de cada Regex com o AFD correspondente.
4. **Tabela de comandos:** um dicionário `nome → definição` (aridade e tipo de cada argumento: `Numero`, `Identificador`, `OpcaoTipo`, `OpcaoStatus`). A validação de argumentos deve ser genérica a partir dessa tabela, não um `if` gigante por comando.
5. **Ordem de verificação** (o programa **para no primeiro erro**):
   - arquivo sem linhas não vazias → erro de programa vazio;
   - primeira linha não vazia diferente de `INICIO_RONDA` → erro nessa linha;
   - para cada linha seguinte, em ordem: `INICIO_RONDA` repetido → erro; `FIM_RONDA` com linhas não vazias depois dele → erro na linha seguinte ao `FIM_RONDA`; comando desconhecido → erro; quantidade de argumentos errada (falta ou excesso) → erro; formato de argumento errado → erro informando qual argumento e o motivo;
   - ao chegar ao fim do arquivo sem `FIM_RONDA` → erro de término ausente;
   - em `FIM_RONDA`: pilha não vazia → erro informando a linha de abertura do bloco do **topo**; nenhuma ação no programa → erro.
6. **Pilha** (`Stack<RegistroBloco>`), com cada registro guardando pelo menos `LinhaAbertura` e `ContemAcao`:
   - `REPETIR n` válido → `Push`;
   - ação válida → se a pilha não estiver vazia, marca `ContemAcao = true` no topo; incrementa o contador de ações do programa;
   - `FIM_REPETIR` com pilha vazia → erro "fechamento de repeticao sem abertura";
   - `FIM_REPETIR` com topo sem ação → erro "bloco aberto na linha X nao possui nenhuma acao";
   - `FIM_REPETIR` válido → `Pop`; se ainda houver bloco abaixo, marca-o como `ContemAcao = true` (a ação interna conta para o externo).
7. **Modo rastreamento** `--trace`: imprime, a cada linha processada, o número da linha, o comando reconhecido e o conteúdo atual da pilha (ex.: `[topo: linha 5 | linha 3]`). Isso é usado na apresentação para mostrar a pilha funcionando.
8. **Uso:** `dotnet run --project src/ZelaValidador -- exemplos/valido_04_aninhado.zela [--trace]`. Exit code `0` = válido, `1` = inválido, `2` = erro de uso (arquivo inexistente ou sem argumento).
9. **Mensagens** em português **sem acentos**, no formato:
   ```
   Arquivo valido: todos os comandos respeitam as regras.
   Erro na linha 7: VISTORIAR exige um tipo e um ponto.
   Erro na linha 4: FOTOGRAFAR recebeu argumento excedente "2".
   Erro na linha 5: "007" nao e um inteiro positivo valido (zeros a esquerda nao sao permitidos).
   Erro na linha 3: "1RUA" nao e um identificador valido (deve comecar com letra A-Z).
   Erro na linha 6: "ATRASADO" nao e um status valido. Use ABERTO, EM_ANDAMENTO ou RESOLVIDO.
   Erro na linha 9: fechamento de repeticao sem abertura.
   Erro: bloco aberto na linha 4 nao foi encerrado.
   ```
10. Código limpo, comentado nos pontos-chave (Regex, pilha, ordem das verificações), sem dependências externas além do xUnit no projeto de testes. Não valide semântica do mundo real (se o ponto existe, se o chamado existe etc.).

## 3. AFDs no JFLAP

Gere dois arquivos `.jff` (XML do JFLAP 7, `<type>fa</type>`) que abram e rodem no JFLAP:

- **`numero_inteiro.jff`** — reconhece exatamente `^[1-9][0-9]*$`. Estados `q0` (inicial) e `q1` (final); `q0 --1..9--> q1`, `q1 --0..9--> q1`. Inclua um estado de rejeição `q2` (não final) para `q0 --0--> q2` e `q2 --0..9--> q2`, deixando o AFD completo sobre o alfabeto {0–9}.
- **`identificador.jff`** — reconhece exatamente `^[A-Z][A-Z0-9_]*$`. Estados `q0` (inicial) e `q1` (final); `q0 --A..Z--> q1`, `q1 --A..Z, 0..9, _--> q1`, e estado de rejeição `q2` para `q0 --0..9, _--> q2` com laço em `q2`.

Regras: **uma transição por símbolo** no arquivo (o JFLAP não aceita intervalos como `[A-Z]`); nomes `q0, q1, q2`; posições `x/y` organizadas para o diagrama ficar legível. No README, mostre o diagrama em texto/Mermaid explicando que "A..Z" é um agrupamento de 26 transições.

Inclua no README uma tabela de cadeias para cada AFD (para rodar em *Input → Multiple Run* do JFLAP), com resultado esperado:
- Número — aceitas: `1`, `9`, `10`, `305`, `1000`; rejeitadas: ε (vazia), `0`, `00`, `007`, `-1`, `3.5`, `1a`.
- Identificador — aceitas: `X`, `RUA_A12`, `P1`, `A_`, `BARREIRO`; rejeitadas: ε (vazia), `1RUA`, `_A`, `rua`, `RUA-1`, `PRACA 7`, `Ç`.

## 4. Arquivos de teste (mínimo 12, extensão `.zela`, na pasta `exemplos/`)

Cada teste inválido deve isolar **um único** problema. Crie:

**Válidos**
1. `valido_01_sem_repeticao.zela` — apenas ações.
2. `valido_02_repeticao_simples.zela` — um bloco `REPETIR`.
3. `valido_03_blocos_consecutivos.zela` — dois blocos lado a lado.
4. `valido_04_aninhado.zela` — bloco dentro de bloco (use o exemplo acima, com linhas vazias e indentação para provar que são ignoradas).

**Inválidos (obrigatórios)**
1. `invalido_01_sem_inicio.zela` — falta `INICIO_RONDA` (ou mal posicionado).
2. `invalido_02_comando_desconhecido.zela` — ex.: `LIMPAR RUA_1`.
3. `invalido_03_argumento_ausente.zela` — ex.: `VISTORIAR BURACO`.
4. `invalido_04_argumento_excedente.zela` — ex.: `FOTOGRAFAR 3 2`.
5. `invalido_05_numero_invalido.zela` — ex.: `REPETIR 007`.
6. `invalido_06_identificador_invalido.zela` — ex.: `IR 1RUA`.
7. `invalido_07_fechamento_sem_abertura.zela` — `FIM_REPETIR` sobrando.
8. `invalido_08_abertura_sem_fechamento.zela` — `REPETIR` sem `FIM_REPETIR`.

**Inválidos extras (recomendados)**
9. `invalido_09_programa_vazio.zela`
10. `invalido_10_bloco_sem_acao.zela`
11. `invalido_11_opcao_inexistente.zela` — ex.: `ATUALIZAR ATRASADO`.
12. `invalido_12_comando_minusculo.zela` — ex.: `ir BARREIRO`.
13. `invalido_13_fim_duplicado.zela`
14. `invalido_14_repetir_zero.zela` — `REPETIR 0`.

No README, monte a tabela: **arquivo | resultado esperado (mensagem exata) | justificativa | resultado obtido**. Preencha "resultado obtido" executando de fato o validador. Os testes xUnit devem comparar a saída real com a mensagem esperada de cada arquivo.

## 5. README.md (material da apresentação)

Inclua, nesta ordem: nome e finalidade da linguagem; tabela de comandos (nome, finalidade, argumentos, exemplo); convenções; as duas expressões regulares com explicação de cada parte; diagramas dos AFDs e tabela de cadeias; explicação da pilha com um rastreamento passo a passo do `valido_04_aninhado.zela` (conteúdo da pilha linha a linha); como executar (`dotnet build`, `dotnet run`, `dotnet test`, script de testes); tabela de testes; roteiro sugerido para a apresentação de 15 minutos (3 min regras, 4 min Regex/AFD/pilha, 5 min demo com um válido aninhado + um erro de comando/argumento + um erro de bloco, 3 min perguntas com alteração ao vivo de um exemplo).

## 6. Critérios de aceite (confira antes de terminar)

- [ ] Exatamente 4 ações (≥ 2 com argumentos), delimitadores e repetição definidos e documentados.
- [ ] Números e identificadores aparecem como argumentos; Regex ancoradas e com `[0-9]`/`[A-Z]` explícitos.
- [ ] Dois `.jff` que abrem no JFLAP, estados `q0, q1, q2`, aceitando exatamente as mesmas cadeias das Regex.
- [ ] Validador usa `Stack<T>` guardando a linha de abertura; aceita aninhamento ilimitado; verifica bloco sem ação.
- [ ] Numeração de linhas preservada com linhas vazias; parada no primeiro erro com linha e causa.
- [ ] ≥ 12 arquivos de teste (4 válidos + 8 inválidos obrigatórios), todos com resultado obtido igual ao esperado; `dotnet test` passando.
- [ ] `--trace` mostrando a pilha.
- [ ] Nenhuma alteração na CidadeAtivaApi; nomes como `ProblamasUrbano` preservados se forem citados.

Ao final, rode o build, os testes e o script em todos os exemplos, e mostre a saída obtida de cada arquivo.
