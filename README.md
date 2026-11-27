# ZELA — Zeladoria Urbana

Projeto A3 da unidade curricular *Teoria da Computação e Compiladores*: definição de uma minilinguagem (ZELA) e um **validador de linha de comando em C# (.NET 10)** que verifica se um arquivo de texto está escrito corretamente nela. O validador não executa, não interpreta e não tem interface gráfica — ele apenas confere se a escrita e a organização do arquivo respeitam a gramática da linguagem.

## 1. Nome e finalidade da linguagem

**Nome:** ZELA (Zeladoria Urbana).

A ZELA nasce do contexto da **CidadeAtivaApi** (Web API em .NET onde cidadãos registram problemas urbanos — buracos, iluminação, enchentes, calçadas, lixo — acompanhados por `ProblamasUrbano`, `TipoProblema` e `StatusProblema`). A ZELA é a linguagem usada pela **equipe de zeladoria da prefeitura** para escrever o **roteiro de uma ronda de campo**: por quais pontos da cidade a equipe passa, que tipo de problema vistoria, quantas fotos registra e qual status atribui ao chamado. Ela é usada por coordenadores e fiscais da zeladoria municipal para planejar deslocamentos entre pontos da cidade, vistorias por tipo de problema, registro fotográfico e atualização do status dos chamados, inclusive repetindo trechos da ronda (por exemplo, passar várias vezes por uma rua com vários buracos). O validador é um projeto separado e **não altera nada da CidadeAtivaApi**.

## 2. Tabela de comandos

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

Blocos podem ser consecutivos e aninhados, sem limite fixo de níveis.

## 3. Convenções obrigatórias

1. Um comando por linha; argumentos separados por um ou mais espaços (ou tabulação). Linhas vazias e indentação são ignoradas, mas a numeração original das linhas é preservada.
2. Palavras de comando em maiúsculas e sem acentos (`ir`, `Ir` ou `REPETÍR` são comandos desconhecidos — não são corrigidos nem normalizados).
3. `INICIO_RONDA` e `FIM_RONDA` aparecem uma única vez, na primeira e na última linha não vazia; todo o resto fica entre eles.
4. O programa precisa de pelo menos uma ação, e cada bloco `REPETIR` também — uma ação dentro de um bloco interno conta para o bloco externo.
5. Sem comentários, textos entre aspas, variáveis, cálculos ou condicionais. Argumento além do previsto é erro.

> **Decisão de projeto:** um identificador lexicamente válido que coincide com uma palavra reservada (ex.: `IR LIXO`) é **aceito** — a verificação é apenas de escrita (léxica/sintática), não de significado. `LIXO` é uma opção fixa de `tipo`, mas nada impede que também seja usado como nome de um ponto da cidade.

## 4. Expressões regulares

Ambas são declaradas como `static readonly Regex` com `RegexOptions.CultureInvariant`, ancoradas com `\A...\z` (equivalente a `^...$`), e usam classes explícitas `[0-9]`/`[A-Z]` em vez de `\d`/`\w`, porque em .NET essas classes abreviadas aceitam dígitos e letras Unicode (ex.: arábicos, acentuados) que não pertencem ao alfabeto do AFD correspondente.

### Inteiro positivo — `src/ZelaValidador/Lexico/Padroes.cs`

```
^[1-9][0-9]*$
```

| Parte | Significado |
|---|---|
| `^` | início da cadeia |
| `[1-9]` | primeiro dígito obrigatoriamente de 1 a 9 — impede zeros à esquerda e a cadeia vazia |
| `[0-9]*` | zero ou mais dígitos adicionais, cada um de 0 a 9 |
| `$` | fim da cadeia — garante que a cadeia inteira (não um trecho) corresponde |

### Identificador — `src/ZelaValidador/Lexico/Padroes.cs`

```
^[A-Z][A-Z0-9_]*$
```

| Parte | Significado |
|---|---|
| `^` | início da cadeia |
| `[A-Z]` | primeira posição obrigatoriamente uma letra maiúscula A–Z |
| `[A-Z0-9_]*` | zero ou mais caracteres seguintes: letra maiúscula, dígito ou sublinhado |
| `$` | fim da cadeia |

## 5. AFDs no JFLAP

Os arquivos `.jff` estão em `jflap/` e usam **uma transição por símbolo** (o JFLAP não aceita intervalos como `[A-Z]`), com estados `q0` (inicial), `q1` (final) e `q2` (rejeição, não final). "A..Z" e "0..9" abaixo representam, cada um, um agrupamento de 26 ou 10 transições individuais no arquivo — não uma única transição de intervalo.

### `numero_inteiro.jff` — reconhece `^[1-9][0-9]*$`

```mermaid
stateDiagram-v2
    [*] --> q0
    q0 --> q1 : 1..9
    q1 --> q1 : 0..9
    q0 --> q2 : 0
    q2 --> q2 : 0..9
    q1 --> [*]
```

Tabela de cadeias (rodar em *Input → Multiple Run* no JFLAP):

| Cadeia | Esperado |
|---|---|
| `1`, `9`, `10`, `305`, `1000` | aceita |
| `` (vazia), `0`, `00`, `007`, `-1`, `3.5`, `1a` | rejeitada |

### `identificador.jff` — reconhece `^[A-Z][A-Z0-9_]*$`

```mermaid
stateDiagram-v2
    [*] --> q0
    q0 --> q1 : A..Z
    q1 --> q1 : A..Z, 0..9, _
    q0 --> q2 : 0..9, _
    q2 --> q2 : A..Z, 0..9, _
    q1 --> [*]
```

Tabela de cadeias:

| Cadeia | Esperado |
|---|---|
| `X`, `RUA_A12`, `P1`, `A_`, `BARREIRO` | aceita |
| `` (vazia), `1RUA`, `_A`, `rua`, `RUA-1`, `PRACA 7`, `Ç` | rejeitada |

Essas mesmas cadeias são verificadas automaticamente contra as Regex do C# em `tests/ZelaValidador.Tests/PadroesTests.cs`.

## 6. A pilha de blocos

Cada `REPETIR` empilha um `RegistroBloco { LinhaAbertura, ContemAcao }`. Uma ação válida marca `ContemAcao = true` no topo da pilha; ao fechar um `FIM_REPETIR`, se o topo nunca recebeu uma ação o arquivo é inválido, e — se ainda houver um bloco abaixo — esse bloco também é marcado como contendo ação (a ação interna "conta" para o externo). `FIM_RONDA` só é aceito se a pilha estiver vazia (todo bloco foi fechado).

Rastreamento passo a passo de `exemplos/valido_04_aninhado.zela` (baseado na saída real de `--trace`, com a coluna "Efeito" explicativa acrescentada à mão; as linhas de delimitador — `INICIO_RONDA` e `FIM_RONDA` — também foram acrescentadas manualmente, pois `--trace` não as imprime; pilha mostrada com o topo primeiro):

| Linha | Comando | Pilha antes de processar | Efeito |
|---|---|---|---|
| 1 | `INICIO_RONDA` | — | delimitador inicial |
| 2 | `IR BARREIRO` | `[vazia]` | ação; nenhum bloco aberto |
| 4 | `REPETIR 3` | `[vazia]` | `Push` → pilha `[linha 4]` |
| 5 | `VISTORIAR BURACO RUA_A12` | `[topo: linha 4]` | ação; marca bloco da linha 4 |
| 6 | `REPETIR 2` | `[topo: linha 4]` | `Push` → pilha `[linha 6, linha 4]` |
| 7 | `FOTOGRAFAR 4` | `[topo: linha 6 \| linha 4]` | ação; marca bloco da linha 6 |
| 8 | `FIM_REPETIR` | `[topo: linha 6 \| linha 4]` | topo (linha 6) tem ação → `Pop`; marca bloco da linha 4 |
| 9 | `ATUALIZAR EM_ANDAMENTO` | `[topo: linha 4]` | ação; marca bloco da linha 4 (já estava marcado) |
| 10 | `FIM_REPETIR` | `[topo: linha 4]` | topo (linha 4) tem ação → `Pop` → pilha `[vazia]` |
| 12 | `IR CENTRO` | `[vazia]` | ação |
| 13 | `VISTORIAR ILUMINACAO PRACA_7` | `[vazia]` | ação |
| 14 | `ATUALIZAR RESOLVIDO` | `[vazia]` | ação |
| 15 | `FIM_RONDA` | `[vazia]` | pilha vazia e há ações → arquivo válido |

(As linhas 3 e 11 são vazias no arquivo e não entram na contagem — a numeração original é preservada, mas essas linhas simplesmente não geram eventos.)

## 7. Como executar

```bash
dotnet build
dotnet run --project src/ZelaValidador -- exemplos/valido_04_aninhado.zela
dotnet run --project src/ZelaValidador -- exemplos/valido_04_aninhado.zela --trace
dotnet test
./executar_testes.sh      # Linux/macOS/Git Bash
./executar_testes.ps1     # Windows PowerShell
```

Códigos de saída: `0` = arquivo válido, `1` = arquivo inválido, `2` = erro de uso (arquivo inexistente ou argumento ausente).

## 8. Tabela de testes

Todos os arquivos abaixo estão em `exemplos/` e têm um teste equivalente em `tests/ZelaValidador.Tests/ValidadorExemplosTests.cs`. O "resultado obtido" foi coletado executando de fato o validador (`./executar_testes.sh`).

| Arquivo | Resultado esperado | Justificativa | Resultado obtido |
|---|---|---|---|
| `valido_01_sem_repeticao.zela` | `Arquivo valido: todos os comandos respeitam as regras.` | só ações, sem `REPETIR` | igual ao esperado |
| `valido_02_repeticao_simples.zela` | `Arquivo valido: todos os comandos respeitam as regras.` | um bloco `REPETIR` com ação | igual ao esperado |
| `valido_03_blocos_consecutivos.zela` | `Arquivo valido: todos os comandos respeitam as regras.` | dois blocos `REPETIR` lado a lado | igual ao esperado |
| `valido_04_aninhado.zela` | `Arquivo valido: todos os comandos respeitam as regras.` | bloco dentro de bloco, com linhas vazias/indentação | igual ao esperado |
| `invalido_01_sem_inicio.zela` | `Erro na linha 1: o arquivo deve iniciar com INICIO_RONDA.` | primeira linha não vazia não é `INICIO_RONDA` | igual ao esperado |
| `invalido_02_comando_desconhecido.zela` | `Erro na linha 2: comando "LIMPAR" desconhecido.` | `LIMPAR` não existe na tabela de comandos | igual ao esperado |
| `invalido_03_argumento_ausente.zela` | `Erro na linha 2: VISTORIAR exige um tipo e um ponto.` | `VISTORIAR` recebeu só 1 de 2 argumentos | igual ao esperado |
| `invalido_04_argumento_excedente.zela` | `Erro na linha 2: FOTOGRAFAR recebeu argumento excedente "2".` | `FOTOGRAFAR` recebeu 2 argumentos, exige 1 | igual ao esperado |
| `invalido_05_numero_invalido.zela` | `Erro na linha 2: "007" nao e um inteiro positivo valido (zeros a esquerda nao sao permitidos).` | `007` tem zero à esquerda | igual ao esperado |
| `invalido_06_identificador_invalido.zela` | `Erro na linha 2: "1RUA" nao e um identificador valido (deve comecar com letra A-Z).` | `1RUA` começa com dígito | igual ao esperado |
| `invalido_07_fechamento_sem_abertura.zela` | `Erro na linha 3: fechamento de repeticao sem abertura.` | `FIM_REPETIR` sem `REPETIR` correspondente | igual ao esperado |
| `invalido_08_abertura_sem_fechamento.zela` | `Erro: bloco aberto na linha 2 nao foi encerrado.` | `REPETIR` da linha 2 nunca é fechado antes do `FIM_RONDA` | igual ao esperado |
| `invalido_09_programa_vazio.zela` | `Erro: arquivo vazio, nenhum comando encontrado.` | arquivo só com linhas em branco | igual ao esperado |
| `invalido_10_bloco_sem_acao.zela` | `Erro na linha 3: bloco aberto na linha 2 nao possui nenhuma acao.` | bloco fechado sem nenhuma ação dentro | igual ao esperado |
| `invalido_11_opcao_inexistente.zela` | `Erro na linha 2: "ATRASADO" nao e um status valido. Use ABERTO, EM_ANDAMENTO ou RESOLVIDO.` | `ATRASADO` não é uma opção fixa de status | igual ao esperado |
| `invalido_12_comando_minusculo.zela` | `Erro na linha 2: comando "ir" desconhecido.` | comandos em minúsculas não são reconhecidos | igual ao esperado |
| `invalido_13_fim_duplicado.zela` | `Erro na linha 4: nenhum comando pode aparecer depois de FIM_RONDA.` | segundo `FIM_RONDA` é conteúdo após o término da ronda | igual ao esperado |
| `invalido_14_repetir_zero.zela` | `Erro na linha 2: "0" nao e um inteiro positivo valido (deve ser maior que zero).` | `REPETIR 0` não é um inteiro positivo | igual ao esperado |
| `invalido_15_sem_fim_ronda.zela` | `Erro: arquivo terminou sem FIM_RONDA.` | o arquivo termina sem a palavra FIM_RONDA | igual ao esperado |

`dotnet test` confirma as 19 linhas acima (mais os testes de Regex) em 43 testes, todos aprovados.

## 9. Roteiro para apresentação (15 minutos)

1. **Regras da linguagem (3 min):** delimitadores, as 4 ações, `REPETIR`/`FIM_REPETIR`, convenções de escrita e a decisão de aceitar identificadores que coincidem com palavras reservadas.
2. **Regex, AFD e pilha (4 min):** mostrar as duas Regex ancoradas, abrir os dois `.jff` no JFLAP e rodar *Multiple Run* com a tabela de cadeias, e explicar a pilha com o rastreamento de `valido_04_aninhado.zela` (seção 6).
3. **Demonstração (5 min):**
   - rodar `valido_04_aninhado.zela` com `--trace` e mostrar a pilha crescendo/encolhendo;
   - rodar um erro de comando/argumento (ex.: `invalido_03_argumento_ausente.zela`);
   - rodar um erro de bloco (ex.: `invalido_08_abertura_sem_fechamento.zela`).
4. **Perguntas com alteração em tempo real (3 min):** editar um dos exemplos ao vivo (ex.: remover o `FIM_REPETIR` de um bloco válido, ou trocar `BURACO` por `ATRASADO`) e rodar o validador de novo para mostrar a nova mensagem de erro.
