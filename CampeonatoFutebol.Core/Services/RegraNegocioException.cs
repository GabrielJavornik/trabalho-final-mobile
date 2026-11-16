namespace CampeonatoFutebol.Core.Services;

public sealed class RegraNegocioException(string mensagem) : Exception(mensagem);
