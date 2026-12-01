namespace CampeonatoFutebol.Core.Services;

/// <summary>Erro de validação cuja mensagem pode ser mostrada diretamente ao usuário.</summary>
public sealed class RegraNegocioException(string mensagem) : Exception(mensagem);
