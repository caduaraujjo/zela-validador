using ZelaValidador.Lexico;

namespace ZelaValidador.Tests;

/// <summary>
/// Testa as duas Regex isoladamente com as mesmas cadeias usadas na tabela
/// de testes dos AFDs no JFLAP (ver README, secao 5).
/// </summary>
public class PadroesTests
{
    [Theory]
    [InlineData("1")]
    [InlineData("9")]
    [InlineData("10")]
    [InlineData("305")]
    [InlineData("1000")]
    public void Numero_aceita_inteiros_positivos_sem_zero_a_esquerda(string token)
    {
        Assert.Matches(Padroes.Numero, token);
    }

    [Theory]
    [InlineData("")]
    [InlineData("0")]
    [InlineData("00")]
    [InlineData("007")]
    [InlineData("-1")]
    [InlineData("3.5")]
    [InlineData("1a")]
    public void Numero_rejeita_cadeias_invalidas(string token)
    {
        Assert.DoesNotMatch(Padroes.Numero, token);
    }

    [Theory]
    [InlineData("X")]
    [InlineData("RUA_A12")]
    [InlineData("P1")]
    [InlineData("A_")]
    [InlineData("BARREIRO")]
    public void Identificador_aceita_cadeias_validas(string token)
    {
        Assert.Matches(Padroes.Identificador, token);
    }

    [Theory]
    [InlineData("")]
    [InlineData("1RUA")]
    [InlineData("_A")]
    [InlineData("rua")]
    [InlineData("RUA-1")]
    [InlineData("PRACA 7")]
    [InlineData("Ç")]
    public void Identificador_rejeita_cadeias_invalidas(string token)
    {
        Assert.DoesNotMatch(Padroes.Identificador, token);
    }
}
