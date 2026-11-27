namespace ZelaValidador.Sintaxe;

/// <summary>Resultado final da validacao de um arquivo ZELA.</summary>
public sealed class ResultadoValidacao
{
    public bool Valido { get; private init; }
    public required string Mensagem { get; init; }

    public static ResultadoValidacao Sucesso() => new()
    {
        Valido = true,
        Mensagem = "Arquivo valido: todos os comandos respeitam as regras."
    };

    public static ResultadoValidacao Falha(string mensagem) => new()
    {
        Valido = false,
        Mensagem = mensagem
    };
}
