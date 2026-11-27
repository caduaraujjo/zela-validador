namespace ZelaValidador.Sintaxe;

/// <summary>
/// Item empilhado quando um bloco REPETIR e aberto. Guarda a linha de
/// abertura (para mensagens de erro) e se alguma acao valida ja foi
/// executada dentro do bloco (regra: todo bloco REPETIR precisa de
/// pelo menos uma acao, direta ou de um bloco aninhado).
/// </summary>
public sealed class RegistroBloco
{
    public required int LinhaAbertura { get; init; }
    public bool ContemAcao { get; set; }
}
