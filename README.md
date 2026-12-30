# Minha Comanda

Aplicativo multiplataforma para registrar comandas e calcular quanto cada pessoa deve pagar, considerando somente os itens que consumiu. Desenvolvido com .NET MAUI e pensado para uso local, inclusive sem conexão com a internet.

> **Estado do projeto:** em desenvolvimento. O repositório inclui um fluxo de geração e publicação de APK Android. Consulte as releases para verificar a disponibilidade de versões.

## Visão geral

Dividir uma conta igualmente pode cobrar de alguém por itens que não consumiu. No Minha Comanda, cada item tem participantes próprios, e os valores são calculados a partir desses grupos. A regra de distribuição de centavos é determinística e preserva o total registrado.

## Funcionalidades

- Criar comandas com estabelecimento, pessoas e horário de chegada.
- Adicionar pessoas a uma comanda em andamento.
- Registrar descrição, preço unitário, quantidade e participantes de cada item.
- Adicionar unidades de itens existentes para grupos específicos de pessoas.
- Ajustar quantidade e preço unitário enquanto a comanda estiver aberta.
- Editar a descrição de itens e excluir comandas mediante confirmação.
- Registrar a quitação e saída de uma pessoa, mantendo a comanda aberta para as demais.
- Consultar consumo e saldo por pessoa, total da comanda e histórico.
- Encerrar comandas e consultar indicadores por período, evolução de gastos e resumos por pessoa, item e estabelecimento.
- Acompanhar horários e permanência da comanda e dos participantes, com médias no painel.
- Alternar entre tema automático, claro e escuro.
- Armazenar os dados localmente no dispositivo, em arquivo JSON privado do aplicativo.

Os dados não são enviados a um servidor nem sincronizados entre dispositivos. A desinstalação do aplicativo ou a limpeza dos dados do app pode remover as comandas armazenadas.

O período dos indicadores pode ser escolhido em uma tela própria, com confirmação antes de atualizar o painel.

Comandas encerradas exibem o resumo financeiro e permitem consultar a divisão de cada item por grupo de participantes.

Os grupos de gastos do painel mostram até cinco cartões por vez e permitem rolar para consultar os demais.

## Tecnologias

- **C#** com nullable reference types e implicit usings habilitados.
- **.NET MAUI** para a interface e os alvos multiplataforma.
- **.NET 11** como framework alvo, conforme os arquivos de projeto.
- **System.Text.Json** para persistência local.
- **xUnit** para testes automatizados de domínio e aplicação.
- **Git** para versionamento.

### Plataformas configuradas

O projeto declara alvos para Android, iOS, Mac Catalyst e Windows. A compilação e execução dependem dos workloads MAUI e SDKs específicos de cada plataforma. iOS e Mac Catalyst requerem ambiente Apple; Windows requer as ferramentas correspondentes.

## Arquitetura

```text
MinhaComanda.slnx
├── MinhaComanda/             # Aplicativo MAUI, apresentação e infraestrutura
│   └── Modules/Tab/
├── MinhaComanda.Application/ # Casos de uso, cálculos e contratos
├── MinhaComanda.Domain/      # Entidades e regras de negócio
└── MinhaComanda.Tests/       # Testes unitários com xUnit
```

O domínio e a aplicação são projetos .NET independentes de MAUI. A infraestrutura implementa o repositório local e a apresentação usa injeção de dependência para acessar os casos de uso. A solução não possui backend, conta de usuário, pagamentos ou sincronização.

## Começar

### Requisitos de desenvolvimento

- SDK do .NET 11 compatível com os projetos.
- Workload do .NET MAUI e SDK da plataforma que será compilada.
- Visual Studio com suporte a MAUI ou CLI do .NET configurada.

Confira os SDKs e workloads instalados:

```bash
dotnet --info
dotnet workload list
```

### Restaurar, compilar e testar

```bash
dotnet restore MinhaComanda.slnx
dotnet test MinhaComanda.Tests/MinhaComanda.Tests.csproj
```

Exemplo de compilação para Android:

```bash
dotnet build MinhaComanda/MinhaComanda.csproj -f net11.0-android
```

### Gerar APK e publicar uma versão

No Windows com PowerShell e workload MAUI Android instalado, gere uma APK localmente:

```powershell
.\instalador\gerar-apk.ps1 -Versao 1.0.0
```

O arquivo será salvo em `artefatos/MinhaComanda-1.0.0-android.apk`. Sem configuração de assinatura, a APK usa a chave de depuração e serve somente para validação. Para gerar uma APK que possa atualizar uma instalação distribuída anteriormente, use sempre a mesma keystore:

```powershell
$env:MINHACOMANDA_ANDROID_KEYSTORE = 'C:\caminho\minhacomanda.keystore'
$env:MINHACOMANDA_ANDROID_ALIAS = 'minhacomanda'
$env:MINHACOMANDA_ANDROID_KEYSTORE_PASSWORD = 'senha-da-keystore'
.\instalador\gerar-apk.ps1 -Versao 1.0.0 -ExigirAssinatura
```

Não versione a keystore nem a senha. Faça backup seguro da keystore: uma APK assinada com outra chave não pode atualizar a instalação existente.

Para publicar, autentique o GitHub CLI com `gh auth login`, configure a keystore e crie a tag no commit desejado:

```powershell
git tag v1.0.0
.\instalador\publicar-release.ps1 -Tag v1.0.0
```

O script compila a APK assinada em uma cópia isolada da tag, salva o arquivo em `artefatos/`, envia a tag ao remoto e cria a GitHub Release com a APK anexada. A compilação ocorre na máquina local. Se a criação da Release falhar, a APK permanece em `artefatos/` para publicação manual com `gh release create`.

Consulte o [guia do usuário](docs/GUIA_DO_USUARIO.md) para instruções de uso do aplicativo.

## Privacidade e armazenamento

As comandas são mantidas no armazenamento privado do aplicativo no dispositivo. A implementação atual usa `System.Text.Json` e não exige conexão de rede. O projeto inclui uma [política de privacidade](docs/privacy-policy.html). Como não há sincronização, os dados não ficam automaticamente disponíveis em outros dispositivos.

## Contribuição

Contribuições são bem-vindas. Consulte o [guia de contribuição](CONTRIBUTING.md) para relatar problemas, preparar o ambiente, validar alterações e abrir pull requests. Para comunicar uma vulnerabilidade, siga a [política de segurança](SECURITY.md).

## Licença

Distribuído sob a licença MIT. Consulte [LICENSE.txt](LICENSE.txt).

### Hierarquia visual da tela inicial

A ação Nova comanda e as comandas em andamento aparecem primeiro. O resumo destaca o total gasto, seguido da quantidade de comandas e da média. Os rankings e o histórico ficam abaixo do resumo.

### Sistema visual

A apresentação utiliza espaçamentos de 8, 16, 24 e 32 unidades e uma escala de 12 tamanhos tipográficos. Os recursos ficam em `Resources/Styles/DesignTokens.xaml` e os valores equivalentes para controles C# em `VisualScale.cs`. Ao alterar a escala, mantenha os dois arquivos alinhados.

O cabeçalho utiliza a ilustração vetorial original `ambient_glass.svg` em preenchimento de ponta a ponta. Gradientes de ambiente e superfícies translúcidas criam camadas visuais nos temas claro e escuro. As transparências são compostas sobre o fundo da tela, sem desfoque nativo.
