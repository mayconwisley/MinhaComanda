# Guia do usuário

Este guia explica como registrar uma comanda, atribuir itens às pessoas e acompanhar os valores calculados pelo Minha Comanda.

## Antes de começar

O aplicativo guarda as informações no próprio dispositivo e funciona sem internet. Os dados não são sincronizados com outros aparelhos. Evite limpar os dados do aplicativo ou desinstalá-lo se quiser manter o histórico salvo.

## Criar uma comanda

1. Na tela inicial, toque em **Nova comanda**.
2. Informe o nome do estabelecimento.
3. Toque em **Continuar**.
4. Digite os nomes das pessoas separados por vírgula, por exemplo: `Ana, Bruno, Caio`.
5. Toque em **Criar comanda**.

O horário de chegada é registrado automaticamente. A comanda será aberta para você começar a lançar os itens.

## Adicionar um item

1. Dentro da comanda, toque em **+ Item**.
2. Preencha descrição, preço por unidade e quantidade na tela **Novo item**.
3. Toque em **Escolher pessoas**.
4. Selecione quem consumiu o item e confirme.

O preço informado é unitário. O total do item é calculado como preço unitário multiplicado pela quantidade. O item só é dividido entre as pessoas selecionadas; por padrão, todas as pessoas ativas aparecem selecionadas.

### Exemplo

Se uma porção custa R$ 30,00 e foi dividida por Ana e Bruno, cada um recebe R$ 15,00 desse item. Uma bebida lançada somente para Ana entra apenas no total dela.

## Ajustar um item existente

Em uma comanda aberta, use **+** e **−** para aumentar ou diminuir a quantidade exibida. Ao adicionar uma unidade pelo botão **+**, ela será dividida entre as pessoas ativas naquele momento. Para escolher outro grupo, toque em **+ Unidade para pessoas...**.

Use **Editar nome** ou **Editar preço** para ajustar o item. Ao remover a última unidade, o aplicativo pede confirmação.

Cada unidade adicionada pode ter um grupo de participantes diferente. As unidades anteriores mantêm o grupo original. Confira os totais por pessoa após fazer ajustes.

## Adicionar alguém que chegou depois

Toque em **+ Pessoa** dentro de uma comanda aberta e informe o nome. A nova pessoa pode participar dos itens lançados a partir daí. Ela não é adicionada automaticamente aos itens anteriores.

## Registrar quitação e saída

Use **Quitar e sair** na linha da pessoa para registrar a quitação do saldo atual e encerrar sua participação. O aplicativo solicita confirmação. A comanda permanece aberta para as demais pessoas.

## Entender os valores

- **Total geral:** soma dos itens lançados na comanda.
- **Consumo:** parcela calculada para a pessoa a partir dos itens dos quais participa.
- **Falta quitar:** consumo menos o valor já registrado como quitado, enquanto a comanda está aberta.
- **Já pago:** soma dos valores registrados como quitados na comanda.
- **Restante a pagar:** total geral menos o valor já pago.

Os valores são apresentados em reais. Quando a divisão gera frações de centavo, a distribuição é determinística e o total das parcelas preserva o valor total do item.

## Encerrar e consultar comandas

Toque em **Fechar** para conferir o total, o valor já quitado e o saldo. Ao tocar em **Encerrar**, o saldo restante é registrado como quitado e o horário de encerramento é salvo. Comandas encerradas ficam disponíveis no histórico e não podem ser editadas.

### Excluir uma comanda

Abra a comanda e toque em **Excluir comanda**. Confirme somente se desejar remover permanentemente seus itens e participantes. A exclusão não pode ser desfeita e altera os indicadores e o histórico.

Na tela inicial, selecione o período dos indicadores. As opções são este mês, mês anterior, últimos 30 dias e todo o período. O painel considera a data local de encerramento das comandas para calcular o total gasto, a quantidade, a média, a evolução de gastos e o ranking de estabelecimentos. A quantidade de abertas agora e a seção de comandas em andamento são globais.

A evolução é agrupada por dia ou, quando os registros abrangem mais de 31 dias, por mês. As cinco comandas encerradas mais recentes do período aparecem abaixo. Use **Ver histórico completo** para consultar todas as encerradas e **Abrir comanda** para ver os detalhes.

### Comparação e análises

- **Comparação de gastos** mostra a diferença em reais e em percentual. Meses completos são comparados ao mês anterior. Os demais filtros usam a janela imediatamente anterior de igual duração. O filtro de todo o período não possui comparação.
- Quando o período anterior tem gasto zero, o percentual fica indisponível. A diferença em reais continua visível.
- **Gastos por pessoa** soma as parcelas dos itens consumidos nas comandas encerradas do período. Nomes iguais, sem distinção de maiúsculas e minúsculas, são agrupados.
- **Itens com maior gasto** lista até dez descrições, ordenadas pelo valor total, com quantidade de unidades e número de comandas.

Na tela de seleção de período, escolha um intervalo e toque em **Aplicar período**. Use **Cancelar** ou volte para manter o filtro atual.

Em uma comanda encerrada, toque em **Ver divisão** no item para consultar as unidades e os participantes de cada grupo. Toque em **Ocultar divisão** para recolher os detalhes.

Nos grupos de gastos por estabelecimento, pessoa e item, até cinco cartões ficam visíveis por vez. Quando houver mais resultados, role dentro do grupo para consultar os demais.

## Alterar o tema

Na tela inicial, toque no controle de tema para alternar entre **Auto**, **Escuro** e **Claro**. A escolha fica salva nas preferências do aplicativo.

## Privacidade e limitações

Os dados ficam no dispositivo, no armazenamento privado do aplicativo. Não há conta, sincronização, envio para servidor ou recurso de backup/exportação implementado. Para mais informações, consulte a [política de privacidade](privacy-policy.html).

O aplicativo está em desenvolvimento. Para instalar no Android, procure uma APK nas releases do repositório, se houver uma publicada. Atualizações exigem a mesma chave de assinatura da instalação anterior. Outras plataformas dependem de compilação específica.

## Tempo de permanência

A chegada da comanda é registrada automaticamente ao criá-la. Ao adicionar uma pessoa depois, o aplicativo registra a chegada dela naquele momento. A opção **Quitar e sair** registra a saída individual. Ao encerrar a comanda, as pessoas ainda ativas recebem o horário de encerramento como saída.

Nos detalhes da comanda, consulte a chegada, a saída e a permanência. Enquanto a comanda estiver aberta, os tempos são atualizados a cada minuto. No dashboard, os cartões de estabelecimentos e de pessoas mostram a permanência média das comandas encerradas no período selecionado. O número entre parênteses indica quantos registros têm horários suficientes para a média.

Comandas antigas podem não ter horários individuais. Esses registros são exibidos como não informados e ficam fora da média de permanência das pessoas.

### Navegação na tela inicial

Use **Nova comanda** no início da tela para registrar uma comanda. A seção **Em andamento** aparece antes do resumo de gastos. Role a tela para consultar os indicadores, rankings e histórico.

O cabeçalho da visão geral apresenta uma ilustração de ponta a ponta. Os cartões e os destaques financeiros usam camadas de cor para facilitar a leitura nos temas claro e escuro.
