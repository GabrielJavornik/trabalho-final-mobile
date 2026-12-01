using CampeonatoFutebol.Core.Models;
using CampeonatoFutebol.Core.Services;
using Microsoft.Maui.Devices;
using Microsoft.Maui.Storage;

namespace CampeonatoFutebol.UI;

/// <summary>Seleção, validação e exibição das imagens de escudo importadas pelo usuário.</summary>
internal static class ImagemDeEscudo
{
    internal const int LimitePixelsPorLado = 2048;

    private static readonly FilePickerFileType TiposAceitos = new(
        new Dictionary<DevicePlatform, IEnumerable<string>>
        {
            [DevicePlatform.Android] = new[] { "image/png", "image/jpeg" },
            [DevicePlatform.WinUI] = new[] { ".png", ".jpg", ".jpeg" }
        });

    // Bytes de início e fim dos formatos aceitos, usados para recusar arquivos truncados ou com extensão trocada.
    private static ReadOnlySpan<byte> AssinaturaPng => [137, 80, 78, 71, 13, 10, 26, 10];
    private static ReadOnlySpan<byte> FimPng => [0, 0, 0, 0, 73, 69, 78, 68, 174, 66, 96, 130];
    private static ReadOnlySpan<byte> AssinaturaJpeg => [255, 216, 255];
    private static ReadOnlySpan<byte> FimJpeg => [255, 217];

    internal static ImageSource CriarFonte(string escudo, byte[]? personalizado) =>
        personalizado is { Length: > 0 }
            ? ImageSource.FromStream(() => new MemoryStream(personalizado, writable: false))
            : ImageSource.FromFile(escudo);

    internal static async Task<byte[]?> EscolherAsync()
    {
        var arquivo = await FilePicker.Default.PickAsync(new PickOptions
        {
            PickerTitle = "Escolher imagem do escudo",
            FileTypes = TiposAceitos
        });

        if (arquivo is null)
            return null;

        // Lê em blocos para interromper cedo arquivos acima do limite, sem carregá-los inteiros na memória.
        await using var origem = await arquivo.OpenReadAsync();
        using var destino = new MemoryStream();
        byte[] bloco = new byte[16_384];
        int lidos;
        while ((lidos = await origem.ReadAsync(bloco.AsMemory())) > 0)
        {
            if (destino.Length + lidos > Equipe.LimiteEscudoPersonalizadoBytes)
                throw new RegraNegocioException("Escolha uma imagem de até 2 MB.");

            destino.Write(bloco, 0, lidos);
        }

        var imagem = destino.ToArray();
        if (!FormatoAceito(imagem))
            throw new RegraNegocioException("Escolha uma imagem PNG ou JPEG válida.");

        await ValidarImagemAsync(imagem);
        return imagem;
    }

    private static bool FormatoAceito(ReadOnlySpan<byte> imagem) =>
        (imagem.StartsWith(AssinaturaPng) && imagem.EndsWith(FimPng)) ||
        (imagem.StartsWith(AssinaturaJpeg) && imagem.EndsWith(FimJpeg));

// Decodifica a imagem com a API nativa de cada plataforma para garantir que ela pode ser exibida.
#if ANDROID
    private static Task ValidarImagemAsync(byte[] imagem) => Task.Run(() =>
    {
        using var opcoes = new Android.Graphics.BitmapFactory.Options { InJustDecodeBounds = true };
        Android.Graphics.BitmapFactory.DecodeByteArray(imagem, 0, imagem.Length, opcoes)?.Dispose();
        ValidarDimensoes(opcoes.OutWidth, opcoes.OutHeight);
        using var bitmap = Android.Graphics.BitmapFactory.DecodeByteArray(imagem, 0, imagem.Length);
        if (bitmap is null)
            throw new RegraNegocioException("A imagem não pôde ser aberta. Escolha outro arquivo.");
    });
#elif WINDOWS
    private static async Task ValidarImagemAsync(byte[] imagem)
    {
        using var origem = new MemoryStream(imagem, writable: false);
        using var copia = origem.AsRandomAccessStream();
        try
        {
            var decoder = await Windows.Graphics.Imaging.BitmapDecoder.CreateAsync(copia);
            ValidarDimensoes(decoder.PixelWidth, decoder.PixelHeight);
            using var bitmap = await decoder.GetSoftwareBitmapAsync();
        }
        catch (Exception erro) when (erro is ArgumentException or System.Runtime.InteropServices.COMException)
        {
            throw new RegraNegocioException("A imagem não pôde ser aberta. Escolha outro arquivo.");
        }
    }
#endif

    private static void ValidarDimensoes(long largura, long altura)
    {
        if (largura <= 0 || altura <= 0)
            throw new RegraNegocioException("A imagem não pôde ser aberta. Escolha outro arquivo.");

        if (largura > LimitePixelsPorLado || altura > LimitePixelsPorLado)
            throw new RegraNegocioException($"A imagem pode ter até {LimitePixelsPorLado} pixels por lado.");
    }
}
