# Minha Comanda

Aplicativo multiplataforma para conferir uma conta de lanchonete ou restaurante. Registre os itens lançados, informe quem consumiu cada um e veja a divisão individual para comparar com a comanda do estabelecimento.

> **Status:** em desenvolvimento. A versão atual é um protótipo funcional de interface e cálculo; os dados ficam somente em memória e são perdidos ao fechar o aplicativo. Ainda não há pacote de instalação publicado.

## O problema que resolve

Uma divisão igual entre todas as pessoas nem sempre é justa. No Minha Comanda, cada item tem seu próprio grupo de participantes: quem não bebeu cerveja não entra na divisão das cervejas, mas continua participando dos petiscos que consumiu.

### Exemplo

| Item | Preço unitário | Quantidade | Participantes | Total |
| --- | ---: | ---: | ---: | ---: |
| Cerveja | R$ 5,00 | 20 | 4 pessoas | R$ 100,00 |
| Petiscos | R$ 45,00 | 2 | 6 pessoas | R$ 90,00 |

Cada item é dividido somente entre as pessoas selecionadas para ele. A distribuição de centavos é determinística e preserva o total do item.

## Funcionalidades disponíveis

- Cadastro de comanda com estabelecimento, pessoas e horário de chegada.
- Lançamento de item com descrição, preço unitário, quantidade e participantes.
- Divisão individual somente entre as pessoas selecionadas em cada item.
- Encerramento da comanda com registro do horário final.
- Dashboard com gasto total, quantidade de comandas, comandas abertas e média por comanda.
- Totais, número de visitas e média de gasto por estabelecimento.
- Gastos divididos por pessoa e histórico de comandas.
- Persistência local no dispositivo, sem conexão com a internet.
- Tema automático, que acompanha a configuração do sistema, com opção de alternar para claro ou escuro.
- Experiência pensada para funcionar sem conexão com a internet.

## Tecnologias

- C# e .NET MAUI.
- Aplicativo de projeto único com alvos Android, iOS, Mac Catalyst e Windows, conforme o ambiente de desenvolvimento.
- Biblioteca de domínio independente da interface MAUI.
- Testes unitários com xUnit.

## Estrutura da solução

```text
.
├── MinhaComanda/                  # Aplicativo .NET MAUI e interface
│   └── Modules/Tab/               # Interface e persistência local das comandas
├── MinhaComanda.Application/      # Casos de uso e contratos de consulta/persistência
├── MinhaComanda.Domain/           # Regras de item e divisão por participante
├── MinhaComanda.Tests/            # Testes automatizados do domínio
├── AGENTS.md                      # Diretrizes de arquitetura e negócio
└── MinhaComanda.slnx              # Solução .NET
```

O projeto segue uma organização modular e mantém regras de negócio e agregações do dashboard fora da camada de apresentação. As comandas são armazenadas como JSON no diretório privado do aplicativo. Os dados permanecem no dispositivo e não são sincronizados ou enviados a um servidor.

## Requisitos

- SDK do .NET compatível com a versão alvo definida nos arquivos de projeto.
- Workloads do .NET MAUI e SDKs específicos da plataforma para compilar ou executar o aplicativo no respectivo sistema.

Confira os workloads instalados:

```bash
dotnet workload list
```

## Compilação e testes

Restaure os pacotes e compile o aplicativo para uma plataforma suportada pelo seu ambiente. Exemplo para Android:

```bash
dotnet restore MinhaComanda.slnx
dotnet build MinhaComanda/MinhaComanda.csproj -f net11.0-android
```

Execute os testes automatizados:

```bash
dotnet test MinhaComanda.Tests/MinhaComanda.Tests.csproj
```

Os alvos de iOS e Mac Catalyst dependem do ambiente Apple e de seus respectivos workloads. O alvo Windows requer as ferramentas de desenvolvimento Windows correspondentes.

## Escopo atual e próximos passos

O projeto ainda está em desenvolvimento e não possui pacote de instalação publicado. Edição e remoção de comandas/itens, seleção múltipla de participantes em um único controle, exportação de dados e cópias de segurança são evoluções possíveis antes de uma versão de produção.

Não há backend, sincronização, conta de usuário ou dependência de conexão de rede.

## Contribuição

Relatos de problemas e sugestões são bem-vindos. Antes de abrir uma alteração, execute os testes e compile ao menos o alvo disponível no seu ambiente. Para regras de negócio e decisões arquiteturais, consulte [AGENTS.md](AGENTS.md).

## Licença

Este projeto está licenciado sob os termos descritos em [LICENSE.txt](LICENSE.txt).
