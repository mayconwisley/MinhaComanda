# Minha Comanda — instruções para agentes

## Objetivo do produto

Aplicativo multiplataforma e offline para registrar comandas por estabelecimento, horário de chegada e encerramento, pessoas e itens, calculando quanto cada pessoa deve pagar. Cada item tem descrição, preço unitário, quantidade e participantes que consumiram aquele item. A divisão é feita somente entre os participantes selecionados para o item. O dashboard resume gastos totais, comandas, médias, estabelecimentos e gastos por pessoa.

## Stack e arquitetura

- Cliente multiplataforma: .NET MAUI, C# moderno, nullable habilitado e implicit usings.
- Monólito modular: um único processo/aplicativo, módulos separados por capacidade de negócio e sem comunicação direta entre detalhes de infraestrutura de módulos.
- Organizar por feature/módulo, mantendo responsabilidades de Domain, Application, Infrastructure e Presentation claramente separadas. Domínio e Application devem ser projetos .NET independentes de MAUI.
- Domain não depende de MAUI, banco, rede ou bibliotecas de apresentação. Application depende do domínio e define contratos; Infrastructure implementa persistência e integrações; Presentation contém páginas, ViewModels e composição MAUI.
- Usar injeção de dependência e abstrações apenas nas fronteiras que precisam ser substituídas ou testadas.
- CQRS: comandos alteram estado; consultas retornam dados. Separar handlers/contratos quando houver um caso de uso, sem adotar mediator ou pipeline genérico sem benefício demonstrável.
- Resultado de operações esperado deve ser explícito (sucesso/falha e erros de validação/domínio). Não usar exceções para fluxo normal.
- Valores monetários devem usar `decimal`; validar preço não negativo, quantidade positiva e ao menos um participante por item. Definir e testar regra de arredondamento e distribuição de centavos, garantindo que a soma das parcelas seja igual ao total do item.
- O aplicativo não requer internet. Persistir dados no dispositivo; não adicionar backend, sincronização ou telemetria sem requisito explícito.
- Uma comanda registra estabelecimento, chegada, participantes, itens e encerramento opcional. Uma comanda encerrada é imutável.
- Preservar a semântica de participantes por item; não dividir o total igualmente entre a mesa toda.

## Erros e Problem Details

- Para falhas locais, retornar erros tipados da aplicação (código estável, mensagem e, quando aplicável, campo) por meio do Result Pattern.
- `ProblemDetails`/RFC 9457 pertence à fronteira HTTP de uma API. Se uma API for adicionada, mapear erros de aplicação para `application/problem+json` com status HTTP apropriado; não adicionar ASP.NET Core ao cliente MAUI apenas para simular esse padrão.

## Qualidade e testes

- Escrever código legível, coeso, com nomes expressivos e métodos pequenos. Aplicar SOLID e Clean Code pragmaticamente; evitar abstrações prematuras, duplicação e dependências desnecessárias.
- Testar regras de domínio e cálculo de divisão com testes unitários determinísticos, incluindo limites, arredondamento e participantes diferentes por item.
- Testar handlers/casos de uso sem UI nem infraestrutura real; usar testes de integração para persistência quando ela existir.
- Preferir testes focados e rápidos. Não tornar lógica de domínio dependente de relógio, rede ou estado global.
- Compilar os alvos disponíveis após mudanças relevantes e relatar limitações de ambiente/plataforma.

## Diretrizes de implementação

- Antes de introduzir persistência, definir casos de uso e contratos; escolher armazenamento local adequado ao produto e manter migrações/versionamento quando necessários.
- ViewModels orquestram estado de tela e comandos/consultas; não conter regra de cálculo financeira.
- Não colocar lógica de negócio em code-behind, XAML, controles MAUI ou infraestrutura.
- Não adicionar autenticação, sincronização, backend, pagamentos ou compartilhamento até existir requisito explícito.
- Manter a experiência em português do Brasil e formatar moeda conforme cultura pt-BR na apresentação, sem armazenar valores como texto formatado.
- Cada mudança deve incluir implementação coerente, documentação pertinente e testes proporcionais ao risco.

## Critérios funcionais centrais

1. Uma comanda pode conter várias pessoas e vários itens.
2. Cada item registra descrição, preço unitário, quantidade e conjunto de pessoas participantes.
3. Total do item = preço unitário × quantidade.
4. A parcela de cada participante considera apenas itens nos quais participa.
5. A distribuição de centavos deve ser determinística e preservar o total exato.

## Fluxos e manutenção atuais

- `GetDashboardReport` calcula indicadores por data local de encerramento. O filtro afeta comandas encerradas; a contagem de abertas é global. Respeitar limites inclusivos e fuso horário nos testes.
- A comparação usa o período anterior correspondente; sem base de gasto, o percentual fica indisponível. Agrupar pessoas e itens por nome sem distinção de maiúsculas e limitar o ranking de itens a dez.
- A quitação individual mantém o valor quitado e desativa a participação. Ao encerrar, o saldo restante é registrado como quitado. A exclusão de comanda é permanente e exige confirmação na interface.
- A persistência usa `JsonTabRepository` no diretório privado do aplicativo. Preservar compatibilidade dos dados existentes ao alterar snapshots e testar alterações de formato.
- A publicação Android usa `instalador/gerar-apk.ps1` e `.github/workflows/android-release.yml`. Nunca versionar keystores ou senhas. Para distribuição, exigir a mesma chave de assinatura entre versões.
- Registrar chegada e saída individual com `DateTimeOffset`. Dados antigos sem horários devem permanecer sem duração informada e ficar fora das médias individuais. Validar a ordem dos horários e calcular durações por instantes.
- Ao alterar fluxos, atualizar `README.md`, `docs/GUIA_DO_USUARIO.md` e os documentos de contribuição ou segurança afetados.
