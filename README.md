# ArkaPro.Order.Api

Orçamentos (inclusive o link público), configurações, seções, condições comerciais, catálogo (serviço, categoria, unidade de medida), análises de IA e a fila FINANCEIRO_SINCRONIZACAO.

Parte da quebra do antigo monólito `arkapro-api`. Banco próprio `ARKAPRO_ORDER`; mesmos ids e nomes de tabela do banco principal.

## Tabelas
ORCAMENTO (CD_CLIENTE → Customer, CD_UNIDADE_OPERACIONAL → Business), ORCAMENTO_ITEM, ORCAMENTO_ITEM_MATERIAL, ORCAMENTO_SESSAO, ORCAMENTO_ENDERECO, ENDERECO, CONFIGURACAO_ORCAMENTO, CONDICAO_COMERCIAL, FINANCEIRO_SINCRONIZACAO, SERVICO, CATEGORIA, UNIDADE_MEDIDA.

Relações com outro domínio guardam só o `CD_` (sem FK) e são buscadas por HTTP nas rotas `internal/*` (cabeçalho `X-Api-Key`).

## Fala com
- Business (`Business:*`): unidades, dados da empresa e equipe (cache no Redis).
- Customer (`Customer:*`): cliente do orçamento, busca por nome e usuários ativos.
- Financial: orçamentos aprovados (fila com retry).
- IA: chama `api/internal/ai/*` daqui (`Ia:ApiKey`).
- Google Maps (distância), Notification (e-mails e sino).

## Rodar local
```bash
dotnet run --project ArkaPro.Order.Api --urls http://localhost:5230
```
A migration roda na subida (`Database:MigrateOnStartup`).

## Importação (uma vez)
Com `Import:MainConnection` apontando para o banco principal (`arkapro`), a primeira subida copia a parte deste domínio numa transação, confere as contagens de origem e destino e grava a linha em `IMPORTACAO`. Nas próximas subidas não faz nada. Se o banco já tiver dados sem a linha em `IMPORTACAO`, recusa e para.

## Produção
Imagem `guuhti/arkapro-order-api` (`./publicar.sh order-api`), container `arkapro-order-api`, env em `docker/vps/.env.order`.
