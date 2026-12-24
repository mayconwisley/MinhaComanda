# Como contribuir

Obrigado pelo interesse em contribuir com o Minha Comanda. Este documento descreve como relatar problemas e propor mudanças que sejam fáceis de revisar e manter.

## Antes de começar

1. Consulte o [README](README.md) para conhecer o projeto e seus requisitos.
2. Leia as instruções de arquitetura e negócio em [AGENTS.md](AGENTS.md).
3. Verifique se já existe uma issue ou pull request sobre o mesmo assunto.
4. Para mudanças maiores ou que alterem o comportamento do produto, abra uma issue antes de implementar. Explique o problema e a solução proposta para alinhar o escopo.

## Preparar o ambiente

Instale o SDK do .NET 11, o workload do .NET MAUI e as ferramentas específicas da plataforma desejada. Confira a instalação:

```bash
dotnet --info
dotnet workload list
```

Restaure as dependências e execute os testes:

```bash
dotnet restore MinhaComanda.slnx
dotnet test MinhaComanda.Tests/MinhaComanda.Tests.csproj
```

Compile um alvo compatível com seu ambiente. Por exemplo:

```bash
dotnet build MinhaComanda/MinhaComanda.csproj -f net11.0-android
```

Os alvos iOS e Mac Catalyst requerem ambiente Apple. A compilação de Windows requer as ferramentas correspondentes. Se uma validação não puder ser executada no seu ambiente, informe o motivo no pull request.

Para mudanças no painel, inclua casos de período vazio, limites de data e comparação sem gasto anterior. Para alterações de persistência, considere dados JSON de versões anteriores. A geração de APK está documentada no [README](README.md); nunca inclua keystores ou senhas no Git.

## Relatar um problema

Abra uma issue com informações suficientes para reproduzir ou avaliar o caso:

- Descreva o comportamento observado e o comportamento esperado.
- Liste os passos para reproduzir o problema.
- Informe a plataforma, versão do sistema e versão do aplicativo, quando disponíveis.
- Inclua mensagens de erro ou capturas de tela úteis, removendo dados pessoais.
- Para uma sugestão, explique qual necessidade ela atende e como o fluxo poderia funcionar.

Não inclua nomes, valores ou outros dados reais de comandas em issues públicas.

## Implementar uma mudança

- Mantenha a solução simples e consistente com os módulos existentes.
- Preserve a separação entre domínio, aplicação, infraestrutura e apresentação.
- Mantenha regras de negócio e cálculos fora da UI e do code-behind.
- Use `decimal` para valores monetários e preserve a distribuição exata dos centavos.
- Preserve a regra de que cada item é dividido somente entre seus participantes.
- Não adicione backend, sincronização, autenticação, telemetria ou dependências sem necessidade do produto e discussão prévia.
- Inclua ou ajuste testes para regras e comportamentos alterados, especialmente cálculos financeiros.
- Atualize a documentação quando mudar um fluxo visível ao usuário, requisito ou forma de desenvolvimento.
- Evite alterações não relacionadas ao escopo da issue.

## Pull requests

Antes de abrir um pull request:

1. Revise o diff e remova arquivos locais, saídas de build e alterações sem relação com a proposta.
2. Execute os testes automatizados.
3. Compile pelo menos um alvo disponível no seu ambiente.
4. Confirme que a documentação pertinente está atualizada.

Na descrição do pull request, informe:

- O problema que a mudança resolve.
- O que foi alterado e decisões relevantes.
- Como validar a mudança, incluindo comandos executados.
- Resultados dos testes e da compilação; registre limitações de ambiente.
- Capturas de tela para mudanças visuais, quando aplicável.
- A issue relacionada, usando `Closes #número` quando o PR a resolver.

Envie mudanças focadas e com descrição clara. A revisão pode pedir ajustes para esclarecer comportamento, cobrir regras importantes ou manter a arquitetura consistente.

Para vulnerabilidades, siga a [política de segurança](SECURITY.md) e evite abrir issues públicas com detalhes exploráveis.

## Licença

Ao contribuir, você concorda que sua contribuição será distribuída sob a licença MIT deste repositório.
