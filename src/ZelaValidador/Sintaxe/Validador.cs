using System.Text.RegularExpressions;
using ZelaValidador.Lexico;

namespace ZelaValidador.Sintaxe;

/// <summary>
/// Analisa um arquivo ZELA linha a linha e decide se ele respeita a
/// gramatica da linguagem. Para no primeiro erro encontrado.
/// </summary>
public static class Validador
{
    private static readonly Regex Separadores = new(@"[ \t]+", RegexOptions.Compiled);

    private sealed record LinhaNaoVazia(int Numero, string Conteudo);

    /// <param name="linhas">
    /// Saida de File.ReadAllLines: linhas[i] corresponde a linha i+1 do arquivo.
    /// Nao remova linhas vazias antes de chamar este metodo - a numeracao
    /// original e recalculada aqui.
    /// </param>
    /// <param name="trace">Se verdadeiro, escreve o progresso da pilha em <paramref name="saidaTrace"/>.</param>
    public static ResultadoValidacao Validar(string[] linhas, bool trace = false, TextWriter? saidaTrace = null)
    {
        var naoVazias = new List<LinhaNaoVazia>();
        for (var i = 0; i < linhas.Length; i++)
        {
            var conteudo = linhas[i].Trim();
            if (conteudo.Length > 0)
            {
                naoVazias.Add(new LinhaNaoVazia(i + 1, conteudo));
            }
        }

        if (naoVazias.Count == 0)
        {
            return ResultadoValidacao.Falha("Erro: arquivo vazio, nenhum comando encontrado.");
        }

        var primeira = naoVazias[0];
        var tokensPrimeira = Tokenizar(primeira.Conteudo);
        if (tokensPrimeira[0] != "INICIO_RONDA")
        {
            return ResultadoValidacao.Falha(
                $"Erro na linha {primeira.Numero}: o arquivo deve iniciar com INICIO_RONDA.");
        }
        if (tokensPrimeira.Length > 1)
        {
            return ResultadoValidacao.Falha(
                $"Erro na linha {primeira.Numero}: INICIO_RONDA recebeu argumento excedente \"{tokensPrimeira[1]}\".");
        }

        var pilha = new Stack<RegistroBloco>();
        var totalAcoes = 0;
        var fimEncontrado = false;

        for (var i = 1; i < naoVazias.Count; i++)
        {
            var linha = naoVazias[i];

            if (fimEncontrado)
            {
                return ResultadoValidacao.Falha(
                    $"Erro na linha {linha.Numero}: nenhum comando pode aparecer depois de FIM_RONDA.");
            }

            var tokens = Tokenizar(linha.Conteudo);
            var cmd = tokens[0];
            var args = tokens.Skip(1).ToArray();

            if (trace)
            {
                saidaTrace?.WriteLine($"linha {linha.Numero}: {cmd} | pilha {FormatarPilha(pilha)}");
            }

            switch (cmd)
            {
                case "INICIO_RONDA":
                    return ResultadoValidacao.Falha(
                        $"Erro na linha {linha.Numero}: INICIO_RONDA so pode aparecer uma vez.");

                case "FIM_RONDA":
                {
                    if (args.Length > 0)
                    {
                        return ResultadoValidacao.Falha(
                            $"Erro na linha {linha.Numero}: FIM_RONDA recebeu argumento excedente \"{args[0]}\".");
                    }

                    if (pilha.Count > 0)
                    {
                        var topo = pilha.Peek();
                        return ResultadoValidacao.Falha(
                            $"Erro: bloco aberto na linha {topo.LinhaAbertura} nao foi encerrado.");
                    }

                    if (totalAcoes == 0)
                    {
                        return ResultadoValidacao.Falha(
                            "Erro: nenhuma acao foi encontrada no programa.");
                    }

                    fimEncontrado = true;
                    continue;
                }

                case "REPETIR":
                {
                    if (args.Length == 0)
                    {
                        return ResultadoValidacao.Falha(
                            $"Erro na linha {linha.Numero}: REPETIR exige uma quantidade de repeticoes.");
                    }
                    if (args.Length > 1)
                    {
                        return ResultadoValidacao.Falha(
                            $"Erro na linha {linha.Numero}: REPETIR recebeu argumento excedente \"{args[1]}\".");
                    }
                    if (!Padroes.Numero.IsMatch(args[0]))
                    {
                        var motivo = Padroes.MotivoNumeroInvalido(args[0]);
                        return ResultadoValidacao.Falha(
                            $"Erro na linha {linha.Numero}: \"{args[0]}\" nao e um inteiro positivo valido ({motivo}).");
                    }

                    pilha.Push(new RegistroBloco { LinhaAbertura = linha.Numero });
                    continue;
                }

                case "FIM_REPETIR":
                {
                    if (args.Length > 0)
                    {
                        return ResultadoValidacao.Falha(
                            $"Erro na linha {linha.Numero}: FIM_REPETIR recebeu argumento excedente \"{args[0]}\".");
                    }
                    if (pilha.Count == 0)
                    {
                        return ResultadoValidacao.Falha(
                            $"Erro na linha {linha.Numero}: fechamento de repeticao sem abertura.");
                    }

                    var topo = pilha.Peek();
                    if (!topo.ContemAcao)
                    {
                        return ResultadoValidacao.Falha(
                            $"Erro na linha {linha.Numero}: bloco aberto na linha {topo.LinhaAbertura} nao possui nenhuma acao.");
                    }

                    pilha.Pop();
                    if (pilha.Count > 0)
                    {
                        pilha.Peek().ContemAcao = true;
                    }
                    continue;
                }

                default:
                {
                    if (!TabelaComandos.Comandos.TryGetValue(cmd, out var definicao))
                    {
                        return ResultadoValidacao.Falha(
                            $"Erro na linha {linha.Numero}: comando \"{cmd}\" desconhecido.");
                    }

                    var erroArgumentos = ValidarArgumentos(linha.Numero, definicao, args);
                    if (erroArgumentos is not null)
                    {
                        return erroArgumentos;
                    }

                    totalAcoes++;
                    if (pilha.Count > 0)
                    {
                        pilha.Peek().ContemAcao = true;
                    }
                    continue;
                }
            }
        }

        if (!fimEncontrado)
        {
            return ResultadoValidacao.Falha("Erro: arquivo terminou sem FIM_RONDA.");
        }

        return ResultadoValidacao.Sucesso();
    }

    private static ResultadoValidacao? ValidarArgumentos(int numeroLinha, DefinicaoComando definicao, string[] args)
    {
        if (args.Length < definicao.Argumentos.Count)
        {
            return ResultadoValidacao.Falha($"Erro na linha {numeroLinha}: {definicao.DescricaoExigencia}");
        }
        if (args.Length > definicao.Argumentos.Count)
        {
            var excedente = args[definicao.Argumentos.Count];
            return ResultadoValidacao.Falha(
                $"Erro na linha {numeroLinha}: {definicao.Nome} recebeu argumento excedente \"{excedente}\".");
        }

        for (var i = 0; i < definicao.Argumentos.Count; i++)
        {
            var token = args[i];
            var tipo = definicao.Argumentos[i];

            switch (tipo)
            {
                case TipoArgumento.Numero:
                    if (!Padroes.Numero.IsMatch(token))
                    {
                        var motivo = Padroes.MotivoNumeroInvalido(token);
                        return ResultadoValidacao.Falha(
                            $"Erro na linha {numeroLinha}: \"{token}\" nao e um inteiro positivo valido ({motivo}).");
                    }
                    break;

                case TipoArgumento.Identificador:
                    if (!Padroes.Identificador.IsMatch(token))
                    {
                        var motivo = Padroes.MotivoIdentificadorInvalido(token);
                        return ResultadoValidacao.Falha(
                            $"Erro na linha {numeroLinha}: \"{token}\" nao e um identificador valido ({motivo}).");
                    }
                    break;

                case TipoArgumento.OpcaoTipo:
                    if (!Padroes.TiposProblema.Contains(token))
                    {
                        return ResultadoValidacao.Falha(
                            $"Erro na linha {numeroLinha}: \"{token}\" nao e um tipo valido. Use {string.Join(", ", Padroes.TiposProblema[..^1])} ou {Padroes.TiposProblema[^1]}.");
                    }
                    break;

                case TipoArgumento.OpcaoStatus:
                    if (!Padroes.StatusProblema.Contains(token))
                    {
                        return ResultadoValidacao.Falha(
                            $"Erro na linha {numeroLinha}: \"{token}\" nao e um status valido. Use {string.Join(", ", Padroes.StatusProblema[..^1])} ou {Padroes.StatusProblema[^1]}.");
                    }
                    break;
            }
        }

        return null;
    }

    private static string[] Tokenizar(string conteudo) => Separadores.Split(conteudo);

    private static string FormatarPilha(Stack<RegistroBloco> pilha)
    {
        if (pilha.Count == 0)
        {
            return "[vazia]";
        }

        return "[topo: " + string.Join(" | ", pilha.Select(r => $"linha {r.LinhaAbertura}")) + "]";
    }
}
