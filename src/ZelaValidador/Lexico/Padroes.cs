using System.Text.RegularExpressions;

namespace ZelaValidador.Lexico;

/// <summary>
/// Expressoes regulares e listas fixas que definem os tokens lexicos da ZELA.
/// Cada Regex corresponde a um AFD completo descrito nos arquivos jflap/*.jff.
/// </summary>
public static class Padroes
{
    // AFD (ver jflap/numero_inteiro.jff):
    //   q0 (inicial) --[1-9]--> q1 (final)
    //   q1 (final)   --[0-9]--> q1 (laco)
    //   q0 --[0]--> q2 (rejeicao); demais simbolos nao tem transicao definida em q0
    //   (o AFD e parcial no JFLAP: esses casos sao rejeitados implicitamente).
    // Usamos \A..\z (equivalente a ^..$ sem multilinha) para casar a cadeia inteira,
    // e [0-9] explicito porque \d tambem aceita digitos Unicode (ex.: arabicos),
    // o que nao corresponde ao alfabeto {0-9} do AFD.
    public static readonly Regex Numero = new(
        @"\A[1-9][0-9]*\z",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    // AFD (ver jflap/identificador.jff):
    //   q0 (inicial) --[A-Z]--> q1 (final)
    //   q1 (final)   --[A-Z0-9_]--> q1 (laco)
    //   q0 --[0-9,_]--> q2 (rejeicao); demais simbolos nao tem transicao definida em q0
    //   (o AFD e parcial no JFLAP: esses casos sao rejeitados implicitamente).
    // [A-Z] explicito pelo mesmo motivo: letras acentuadas/minusculas nao fazem
    // parte do alfabeto do AFD e nao devem ser aceitas por conveniencia do .NET.
    public static readonly Regex Identificador = new(
        @"\A[A-Z][A-Z0-9_]*\z",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    /// <summary>Opcoes fixas aceitas para o argumento "tipo" de VISTORIAR.</summary>
    public static readonly string[] TiposProblema =
    {
        "BURACO", "ILUMINACAO", "ENCHENTE", "CALCADA", "LIXO", "OUTRO"
    };

    /// <summary>Opcoes fixas aceitas para o argumento "status" de ATUALIZAR.</summary>
    public static readonly string[] StatusProblema =
    {
        "ABERTO", "EM_ANDAMENTO", "RESOLVIDO"
    };

    /// <summary>Explica por que um token nao e um inteiro positivo valido.</summary>
    public static string MotivoNumeroInvalido(string token)
    {
        if (token.Length == 0) return "valor vazio";

        if (token[0] is '-' or '+') return "sinal nao e permitido";
        if (token.Contains('.')) return "parte decimal nao e permitida";
        if (!token.All(c => c is >= '0' and <= '9')) return "deve conter apenas digitos";
        if (token == "0") return "deve ser maior que zero";
        if (token[0] == '0') return "zeros a esquerda nao sao permitidos";

        return "formato invalido";
    }

    /// <summary>Explica por que um token nao e um identificador valido.</summary>
    public static string MotivoIdentificadorInvalido(string token)
    {
        if (token.Length == 0) return "valor vazio";
        if (token[0] is < 'A' or > 'Z') return "deve comecar com letra A-Z";

        return "deve conter apenas letras maiusculas, digitos ou sublinhado";
    }
}
