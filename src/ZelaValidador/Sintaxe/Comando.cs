namespace ZelaValidador.Sintaxe;

/// <summary>Tipo lexico/semantico esperado para um argumento de comando.</summary>
public enum TipoArgumento
{
    Numero,
    Identificador,
    OpcaoTipo,
    OpcaoStatus
}

/// <summary>
/// Define um comando-acao da ZELA: nome, aridade (quantidade e tipo de cada
/// argumento, na ordem) e a mensagem usada quando a quantidade de argumentos
/// esta errada.
/// </summary>
public sealed record DefinicaoComando(
    string Nome,
    IReadOnlyList<TipoArgumento> Argumentos,
    string DescricaoExigencia);

/// <summary>
/// Tabela das quatro acoes da ZELA. REPETIR, FIM_REPETIR, INICIO_RONDA e
/// FIM_RONDA sao estruturais (nao sao acoes) e por isso tem tratamento
/// proprio em <see cref="Validador"/>, fora desta tabela.
/// </summary>
public static class TabelaComandos
{
    public static readonly IReadOnlyDictionary<string, DefinicaoComando> Comandos =
        new Dictionary<string, DefinicaoComando>
        {
            ["IR"] = new DefinicaoComando(
                "IR",
                new[] { TipoArgumento.Identificador },
                "IR exige um ponto."),

            ["VISTORIAR"] = new DefinicaoComando(
                "VISTORIAR",
                new[] { TipoArgumento.OpcaoTipo, TipoArgumento.Identificador },
                "VISTORIAR exige um tipo e um ponto."),

            ["FOTOGRAFAR"] = new DefinicaoComando(
                "FOTOGRAFAR",
                new[] { TipoArgumento.Numero },
                "FOTOGRAFAR exige uma quantidade."),

            ["ATUALIZAR"] = new DefinicaoComando(
                "ATUALIZAR",
                new[] { TipoArgumento.OpcaoStatus },
                "ATUALIZAR exige um status."),
        };
}
