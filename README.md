# Organizador de Campeonatos de Futebol

Aplicativo em português do Brasil para organizar torneios de pontos corridos. Cadastre campeonatos e equipes, agende partidas e lance resultados. A classificação é calculada com os placares finalizados. O app usa C#, XAML, .NET MAUI, SQLite e MVVM e tem alvos para Android e Windows.

## Pré-requisitos

- Um computador Windows com Visual Studio instalado. Para executar o alvo Windows, use o Windows 10 versão 1809 (build 17763) ou posterior.
- Visual Studio 2026 com suporte ao SDK **.NET 11**, carga de trabalho **Desenvolvimento de interface do usuário de aplicativo multiplataforma do .NET** e componentes de Android. Este projeto foi preparado com o SDK **11.0.100**, workload .NET MAUI **11.0.0** e pacote `Microsoft.Maui.Controls` **11.0.0**.
- Para Android, instale pelo Visual Studio o SDK Android **API 37**, Build-Tools **37.0.0** e OpenJDK **21**. Para testar, use o Gerenciador de Dispositivos Android para criar um emulador (por exemplo, Pixel 7 com API 36) ou conecte um aparelho com a depuração USB habilitada. O alvo aceita Android 7.0 (API 24) ou posterior.
- Acesso ao NuGet no primeiro restore, caso os pacotes ainda não estejam no cache.

## Executar no Visual Studio

1. Extraia o ZIP para uma pasta local e abra `CampeonatoFutebol.slnx`.
2. A solução define `CampeonatoFutebol` como projeto de inicialização padrão. Se o Visual Studio tiver salvo outra seleção ou avisar que uma biblioteca de classes não pode ser iniciada, clique com o botão direito em **CampeonatoFutebol** no Gerenciador de Soluções e escolha **Definir como Projeto de Inicialização**. O projeto `CampeonatoFutebol.Core` fornece as regras e o acesso ao banco usados pelo aplicativo.
3. No seletor de destino ao lado do botão verde, abra a seta de **Windows Machine** e escolha **Android Emulators → Pixel 7 - API 36.0** ou seu dispositivo Android. Se **Android Emulators** não aparecer, confira se o seletor de projeto à esquerda mostra **CampeonatoFutebol**. Para executar no Windows, escolha **Windows Machine**.
4. Pressione **F5**. Na tela inicial, selecione **Ver campeonatos**, preencha **Nome do campeonato** e toque em **Adicionar**. O campeonato novo fica ativo por padrão. Use **Editar** para incluir uma descrição ou mudar a situação. Toque em **Abrir** para acessar **Equipes**, **Partidas** e **Classificação**.

Para compilar no terminal, use a pasta da solução:

```powershell
dotnet build .\CampeonatoFutebol\CampeonatoFutebol.csproj -f net11.0-android
dotnet build .\CampeonatoFutebol\CampeonatoFutebol.csproj -f net11.0-windows10.0.19041.0
```

## Organização do código

| Pasta | Responsabilidade |
| --- | --- |
| `CampeonatoFutebol/Views` | Páginas XAML, menu, abas, listas e formulários modais. |
| `CampeonatoFutebol/ViewModels` | Estado da tela, bindings, comandos de cadastro, edição, exclusão e filtros. |
| `CampeonatoFutebol/UI` e `CampeonatoFutebol/Services` | Configuração da navegação e serviço de avisos breves. |
| `CampeonatoFutebol/Platforms` | Inicialização e recursos específicos de Android e Windows. |
| `CampeonatoFutebol/Resources` | Ícones e escudos incluídos no app. |
| `CampeonatoFutebol.Core/Models` | Entidades de campeonato, equipe e partida e dados da classificação. |
| `CampeonatoFutebol.Core/Data` | Repositório e esquema SQLite com três tabelas e vínculos protegidos. |
| `CampeonatoFutebol.Core/Services` | Cálculo da classificação separado da interface. |
| `CampeonatoFutebol.Verificacao` | Verificações executáveis de persistência, integridade e pontuação. |

## Escudos das equipes

Em **Equipes**, abra **Nova equipe** ou **Editar**. O seletor mantém o escudo padrão e oferece 20 modelos genéricos nas cores dos clubes da Série A de 2026. A [lista oficial de clubes da CBF](https://www.cbf.com.br/futebol-brasileiro/times/campeonato-brasileiro/serie-a/2026) é a referência dos participantes. A atualização preserva os modelos azul e vermelho já salvos e troca a antiga opção Dourado pelo padrão.

Para usar uma imagem sua, toque em **Escolher imagem** e selecione um arquivo PNG ou JPEG de até **2 MiB** e **2048 pixels por lado** no seletor do Android ou Windows. Confira a prévia e toque em **Salvar**. Use **Trocar imagem** para substituir a imagem importada ou **Usar escudo padrão** para restaurar o modelo inicial.

O aplicativo salva a imagem importada como dado binário opcional na tabela `Equipes` do SQLite. O escudo salvo permanece quando o aplicativo é fechado ou o arquivo original é movido.

## Regras do campeonato

A partida exige duas equipes diferentes do próprio campeonato. Partidas agendadas aceitam placar em branco. Para finalizar, informe os dois gols com números inteiros de zero em diante. Uma equipe usada em partidas só pode ser excluída depois que esses vínculos forem removidos. O arquivo `campeonatos.sqlite3` fica no armazenamento local do app e preserva os registros entre sessões.

Ao abrir um banco da versão anterior, a atualização remove o campeonato de exemplo identificado pelo aplicativo e seus vínculos. Campeonatos criados pelo usuário e os dados vinculados a eles permanecem.

A tabela inclui todas as equipes e contabiliza apenas partidas finalizadas. A vitória vale três pontos, o empate vale um e a derrota vale zero. Os critérios de ordem são pontos, saldo de gols e gols marcados, seguidos pelo nome da equipe em ordem alfabética.

## Exercitar as regras e a persistência

```powershell
dotnet run --project .\CampeonatoFutebol.Verificacao\CampeonatoFutebol.Verificacao.csproj
```

Na rodada anterior à importação de escudos, sete grupos do console passaram. Eles cobrem o CRUD nas três tabelas, a integridade do SQLite, a busca por nome, o recálculo da classificação, a persistência e a migração do banco legado. No teste de migração, dois campeonatos tinham o mesmo nome. O campeonato do usuário, suas equipes e seu placar foram preservados.

No emulador Pixel 7 com Android API 36, foram verificados o CRUD de campeonatos, equipes e partidas, as buscas, os filtros e a navegação. No cenário de teste, a classificação mostrou três pontos para a vitória por 2 a 1 e um ponto para cada equipe após as correções para 1 a 1 e 0 a 0. O placar persistiu depois de fechar e reabrir o app. Voltar a partida para agendada e excluir um resultado recalculou a classificação. Cancelar a exclusão preservou o resultado.

Os testes da atualização no emulador confirmaram a remoção do torneio de exemplo legado, a validação do nome, o cadastro direto de campeonato ativo, a persistência após reabrir e as opções de cancelar ou confirmar a exclusão. A atualização compilou para Android e Windows. A abertura da janela do Windows x64 foi verificada na rodada anterior. O [relatório em PDF](output/pdf/Relatorio-CampeonatoFutebol.pdf) documenta as telas e os resultados.

A atualização dos escudos compilou para Android e Windows. Os testes no Android cobriram a escolha do modelo Bahia, o cancelamento do seletor, a importação de PNG, a prévia, a persistência sem o arquivo original e a volta ao escudo padrão. A migração foi conferida diretamente no SQLite. A importação de JPEG e o seletor no Windows ficaram pendentes de teste manual. O Controle Inteligente de Aplicativos do Windows bloqueou a execução da nova versão do console C# neste computador.

## Roteiro curto para a apresentação

1. Abra o menu lateral e entre em **Campeonatos**. Digite **Copa do Bairro** no campo **Nome do campeonato** e toque em **Adicionar**. Use **Editar** para incluir uma descrição e mostre a busca pelo nome.
2. Toque em **Abrir** e cadastre duas equipes. Escolha um modelo do catálogo em uma equipe e importe uma imagem na outra. Agende uma partida com placar em branco e mostre a busca e os filtros da aba **Partidas**.
3. Finalize a partida em **2 a 1**, confira os **3 pontos** do vencedor em **Classificação** e corrija o resultado para **1 a 1**. As equipes ficam com **1 ponto** cada.
4. Ajuste o placar para **0 a 0** e confira que é um resultado válido. Volte a partida para agendada e veja a pontuação voltar a zero. Finalize de novo, cancele uma exclusão e confirme outra. Confira que o resultado desaparece da tabela só depois da confirmação.
5. Feche e reabra o app para confirmar a persistência. Mostre o relatório com as capturas e os resultados registrados na seção de verificações.
