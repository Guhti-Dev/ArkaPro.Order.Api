using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ArkaPro.Order.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Inicial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CATEGORIA",
                columns: table => new
                {
                    CD_CATEGORIA = table.Column<Guid>(type: "uuid", nullable: false),
                    CD_UNIDADE_OPERACIONAL = table.Column<Guid>(type: "uuid", nullable: false),
                    NOME = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    DSC_CATEGORIA = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    COR = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    STATUS = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    DT_CRIACAO = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DT_ATUALIZACAO = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CATEGORIA", x => x.CD_CATEGORIA);
                });

            migrationBuilder.CreateTable(
                name: "CONDICAO_COMERCIAL",
                columns: table => new
                {
                    CD_CONDICAO_COMERCIAL = table.Column<Guid>(type: "uuid", nullable: false),
                    CD_EMPRESA = table.Column<Guid>(type: "uuid", nullable: false),
                    VALIDADE = table.Column<int>(type: "integer", nullable: false, defaultValue: 10),
                    UNIDADE_VALIDADE = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "Days"),
                    PAGAMENTO = table.Column<decimal>(type: "numeric(18,2)", nullable: false, defaultValue: 50m),
                    TIPO_PAGAMENTO = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "Percentage"),
                    DSC_OBSERVACAO = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    DT_CRIACAO = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DT_ATUALIZACAO = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CONDICAO_COMERCIAL", x => x.CD_CONDICAO_COMERCIAL);
                });

            migrationBuilder.CreateTable(
                name: "CONFIGURACAO_ORCAMENTO",
                columns: table => new
                {
                    CD_CONFIGURACAO_ORCAMENTO = table.Column<Guid>(type: "uuid", nullable: false),
                    CD_EMPRESA = table.Column<Guid>(type: "uuid", nullable: false),
                    DSC_RODAPE = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    DSC_FRASE = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    EXIBE_ACRESCIMO = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    EXIBE_CUSTO_MATERIAL = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    EXIBE_DESCONTO = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    PERMITE_ALTERAR_PRECO_SERVICO = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    PERMITE_ALTERAR_DESCRICAO_SERVICO = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true),
                    USA_SESSAO = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false),
                    ROTULO_SESSAO = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false, defaultValue: "Seção"),
                    CASAS_DECIMAIS_QUANTIDADE = table.Column<int>(type: "integer", nullable: true),
                    DT_CRIACAO = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DT_ATUALIZACAO = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CONFIGURACAO_ORCAMENTO", x => x.CD_CONFIGURACAO_ORCAMENTO);
                });

            migrationBuilder.CreateTable(
                name: "ENDERECO",
                columns: table => new
                {
                    CD_ENDERECO = table.Column<Guid>(type: "uuid", nullable: false),
                    CEP = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    LOGRADOURO = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    NUMERO = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    COMPLEMENTO = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    BAIRRO = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    CIDADE = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    UF = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    PAIS = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    DT_CRIACAO = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DT_ATUALIZACAO = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ENDERECO", x => x.CD_ENDERECO);
                });

            migrationBuilder.CreateTable(
                name: "FINANCEIRO_SINCRONIZACAO",
                columns: table => new
                {
                    CD_PUBLICO_ORCAMENTO = table.Column<Guid>(type: "uuid", nullable: false),
                    PENDENTE = table.Column<bool>(type: "boolean", nullable: false),
                    VERSAO = table.Column<long>(type: "bigint", nullable: false),
                    TENTATIVAS = table.Column<int>(type: "integer", nullable: false),
                    DT_PROXIMA_TENTATIVA = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DT_ULTIMO_ENVIO = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    RESULTADO = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    DSC_ULTIMO_ERRO = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    DT_CRIACAO = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DT_ATUALIZACAO = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FINANCEIRO_SINCRONIZACAO", x => x.CD_PUBLICO_ORCAMENTO);
                });

            migrationBuilder.CreateTable(
                name: "IMPORTACAO",
                columns: table => new
                {
                    NOME = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    DT_IMPORTACAO = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CONTAGENS = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IMPORTACAO", x => x.NOME);
                });

            migrationBuilder.CreateTable(
                name: "ORCAMENTO",
                columns: table => new
                {
                    CD_ORCAMENTO = table.Column<Guid>(type: "uuid", nullable: false),
                    CD_PUBLICO = table.Column<Guid>(type: "uuid", nullable: false),
                    CD_UNIDADE_OPERACIONAL = table.Column<Guid>(type: "uuid", nullable: false),
                    CD_CLIENTE = table.Column<Guid>(type: "uuid", nullable: false),
                    NUMERO = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    STATUS = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    DT_EMISSAO = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DT_VALIDADE = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DT_ABERTURA = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DT_DECISAO = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    SUBTOTAL = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    DESCONTO = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    ACRESCIMO = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    TOTAL = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    CUSTO_MATERIAL = table.Column<decimal>(type: "numeric(18,2)", nullable: true),
                    REPASSA_MATERIAL = table.Column<bool>(type: "boolean", nullable: false),
                    LUCRO = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    EXIBE_ACRESCIMO = table.Column<bool>(type: "boolean", nullable: false),
                    EXIBE_VALOR_MATERIAL = table.Column<bool>(type: "boolean", nullable: false),
                    CD_COLABORADOR_CRIACAO = table.Column<Guid>(type: "uuid", nullable: true),
                    CD_COLABORADOR_ATUALIZACAO = table.Column<Guid>(type: "uuid", nullable: true),
                    DSC_OBSERVACAO = table.Column<string>(type: "character varying(10000)", maxLength: 10000, nullable: true),
                    VALIDADE = table.Column<int>(type: "integer", nullable: true),
                    UNIDADE_VALIDADE = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    PAGAMENTO = table.Column<decimal>(type: "numeric(18,2)", nullable: true),
                    TIPO_PAGAMENTO = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    ACRESCIMO_PERCENTUAL = table.Column<decimal>(type: "numeric(9,2)", nullable: true),
                    ROTULO_SESSAO = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    DSC_RODAPE = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    DADOS_EMPRESA = table.Column<string>(type: "jsonb", nullable: true),
                    DADOS_CLIENTE = table.Column<string>(type: "jsonb", nullable: true),
                    DT_CRIACAO = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DT_ATUALIZACAO = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    APROVACAO_LINK = table.Column<bool>(type: "boolean", nullable: false),
                    CD_SEGURANCA = table.Column<string>(type: "character varying(7)", maxLength: 7, nullable: true),
                    SERVICO_ENDERECO_CLIENTE = table.Column<bool>(type: "boolean", nullable: false),
                    DISTANCIA_KM = table.Column<decimal>(type: "numeric(10,2)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ORCAMENTO", x => x.CD_ORCAMENTO);
                });

            migrationBuilder.CreateTable(
                name: "ORCAMENTO_SESSAO",
                columns: table => new
                {
                    CD_ORCAMENTO_SESSAO = table.Column<Guid>(type: "uuid", nullable: false),
                    CD_EMPRESA = table.Column<Guid>(type: "uuid", nullable: false),
                    NOME = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    NOME_BUSCA = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    GERAL = table.Column<bool>(type: "boolean", nullable: false),
                    DT_CRIACAO = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DT_ATUALIZACAO = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ORCAMENTO_SESSAO", x => x.CD_ORCAMENTO_SESSAO);
                });

            migrationBuilder.CreateTable(
                name: "UNIDADE_MEDIDA",
                columns: table => new
                {
                    CD_UNIDADE_MEDIDA = table.Column<Guid>(type: "uuid", nullable: false),
                    NOME = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    SIMBOLO = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UNIDADE_MEDIDA", x => x.CD_UNIDADE_MEDIDA);
                });

            migrationBuilder.CreateTable(
                name: "ORCAMENTO_ENDERECO",
                columns: table => new
                {
                    CD_ORCAMENTO = table.Column<Guid>(type: "uuid", nullable: false),
                    CD_ENDERECO = table.Column<Guid>(type: "uuid", nullable: false),
                    DT_CRIACAO = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ORCAMENTO_ENDERECO", x => new { x.CD_ORCAMENTO, x.CD_ENDERECO });
                    table.ForeignKey(
                        name: "FK_ORCAMENTO_ENDERECO_CD_ENDERECO",
                        column: x => x.CD_ENDERECO,
                        principalTable: "ENDERECO",
                        principalColumn: "CD_ENDERECO",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ORCAMENTO_ENDERECO_CD_ORCAMENTO",
                        column: x => x.CD_ORCAMENTO,
                        principalTable: "ORCAMENTO",
                        principalColumn: "CD_ORCAMENTO",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ORCAMENTO_ITEM",
                columns: table => new
                {
                    CD_ORCAMENTO_ITEM = table.Column<Guid>(type: "uuid", nullable: false),
                    CD_ORCAMENTO = table.Column<Guid>(type: "uuid", nullable: false),
                    CD_SERVICO = table.Column<Guid>(type: "uuid", nullable: false),
                    NOME_SERVICO = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    UNIDADE_MEDIDA = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "un"),
                    PRECO_UNITARIO = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    QUANTIDADE = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    PRECO_TOTAL = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    DESCONTO = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    ACRESCIMO = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    PRECO_FINAL = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    DSC_ITEM = table.Column<string>(type: "character varying(10000)", maxLength: 10000, nullable: true),
                    ORDEM = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    CD_ORCAMENTO_SESSAO = table.Column<Guid>(type: "uuid", nullable: true),
                    NOME_SESSAO = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ORCAMENTO_ITEM", x => x.CD_ORCAMENTO_ITEM);
                    table.ForeignKey(
                        name: "FK_ORCAMENTO_ITEM_CD_ORCAMENTO",
                        column: x => x.CD_ORCAMENTO,
                        principalTable: "ORCAMENTO",
                        principalColumn: "CD_ORCAMENTO",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ORCAMENTO_ITEM_CD_ORCAMENTO_SESSAO",
                        column: x => x.CD_ORCAMENTO_SESSAO,
                        principalTable: "ORCAMENTO_SESSAO",
                        principalColumn: "CD_ORCAMENTO_SESSAO",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "SERVICO",
                columns: table => new
                {
                    CD_SERVICO = table.Column<Guid>(type: "uuid", nullable: false),
                    CD_UNIDADE_OPERACIONAL = table.Column<Guid>(type: "uuid", nullable: false),
                    CD_CATEGORIA = table.Column<Guid>(type: "uuid", nullable: true),
                    CD_UNIDADE_MEDIDA = table.Column<Guid>(type: "uuid", nullable: false),
                    NOME = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    DSC_SERVICO = table.Column<string>(type: "character varying(10000)", maxLength: 10000, nullable: true),
                    PRECO = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    DURACAO_ESTIMADA = table.Column<int>(type: "integer", nullable: true),
                    STATUS = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    URL_IMAGEM = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    DT_CRIACAO = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    DT_ATUALIZACAO = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CD_COLABORADOR_CRIACAO = table.Column<Guid>(type: "uuid", nullable: true),
                    CD_COLABORADOR_ATUALIZACAO = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SERVICO", x => x.CD_SERVICO);
                    table.ForeignKey(
                        name: "FK_SERVICO_CD_CATEGORIA",
                        column: x => x.CD_CATEGORIA,
                        principalTable: "CATEGORIA",
                        principalColumn: "CD_CATEGORIA",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SERVICO_CD_UNIDADE_MEDIDA",
                        column: x => x.CD_UNIDADE_MEDIDA,
                        principalTable: "UNIDADE_MEDIDA",
                        principalColumn: "CD_UNIDADE_MEDIDA",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ORCAMENTO_ITEM_MATERIAL",
                columns: table => new
                {
                    CD_ORCAMENTO_ITEM_MATERIAL = table.Column<Guid>(type: "uuid", nullable: false),
                    CD_ORCAMENTO_ITEM = table.Column<Guid>(type: "uuid", nullable: false),
                    CD_MATERIAL = table.Column<Guid>(type: "uuid", nullable: true),
                    NOME = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    PRECO_UNITARIO = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    QUANTIDADE = table.Column<decimal>(type: "numeric(18,4)", nullable: false),
                    PRECO_TOTAL = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    ORIGEM = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ORCAMENTO_ITEM_MATERIAL", x => x.CD_ORCAMENTO_ITEM_MATERIAL);
                    table.ForeignKey(
                        name: "FK_ORCAMENTO_ITEM_MATERIAL_CD_ORCAMENTO_ITEM",
                        column: x => x.CD_ORCAMENTO_ITEM,
                        principalTable: "ORCAMENTO_ITEM",
                        principalColumn: "CD_ORCAMENTO_ITEM",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CATEGORIA_CD_UNIDADE_OPERACIONAL",
                table: "CATEGORIA",
                column: "CD_UNIDADE_OPERACIONAL");

            migrationBuilder.CreateIndex(
                name: "IX_CONDICAO_COMERCIAL_CD_EMPRESA",
                table: "CONDICAO_COMERCIAL",
                column: "CD_EMPRESA",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CONFIGURACAO_ORCAMENTO_CD_EMPRESA",
                table: "CONFIGURACAO_ORCAMENTO",
                column: "CD_EMPRESA",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FINANCEIRO_SINCRONIZACAO_PENDENTE_DT_PROXIMA_TENTATIVA",
                table: "FINANCEIRO_SINCRONIZACAO",
                columns: new[] { "PENDENTE", "DT_PROXIMA_TENTATIVA" });

            migrationBuilder.CreateIndex(
                name: "IX_ORCAMENTO_CD_UNIDADE_OPERACIONAL_DT_ABERTURA",
                table: "ORCAMENTO",
                columns: new[] { "CD_UNIDADE_OPERACIONAL", "DT_ABERTURA" });

            migrationBuilder.CreateIndex(
                name: "IX_ORCAMENTO_CD_UNIDADE_OPERACIONAL_DT_DECISAO",
                table: "ORCAMENTO",
                columns: new[] { "CD_UNIDADE_OPERACIONAL", "DT_DECISAO" });

            migrationBuilder.CreateIndex(
                name: "IX_ORCAMENTO_ENDERECO_CD_ENDERECO",
                table: "ORCAMENTO_ENDERECO",
                column: "CD_ENDERECO");

            migrationBuilder.CreateIndex(
                name: "IX_ORCAMENTO_ITEM_CD_ORCAMENTO",
                table: "ORCAMENTO_ITEM",
                column: "CD_ORCAMENTO");

            migrationBuilder.CreateIndex(
                name: "IX_ORCAMENTO_ITEM_CD_ORCAMENTO_SESSAO",
                table: "ORCAMENTO_ITEM",
                column: "CD_ORCAMENTO_SESSAO");

            migrationBuilder.CreateIndex(
                name: "IX_ORCAMENTO_ITEM_MATERIAL_CD_ORCAMENTO_ITEM",
                table: "ORCAMENTO_ITEM_MATERIAL",
                column: "CD_ORCAMENTO_ITEM");

            migrationBuilder.CreateIndex(
                name: "UK_ORCAMENTO_SESSAO",
                table: "ORCAMENTO_SESSAO",
                columns: new[] { "CD_EMPRESA", "NOME_BUSCA" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SERVICO_CD_CATEGORIA",
                table: "SERVICO",
                column: "CD_CATEGORIA");

            migrationBuilder.CreateIndex(
                name: "IX_SERVICO_CD_UNIDADE_MEDIDA",
                table: "SERVICO",
                column: "CD_UNIDADE_MEDIDA");

            migrationBuilder.CreateIndex(
                name: "IX_SERVICO_CD_UNIDADE_OPERACIONAL",
                table: "SERVICO",
                column: "CD_UNIDADE_OPERACIONAL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CONDICAO_COMERCIAL");

            migrationBuilder.DropTable(
                name: "CONFIGURACAO_ORCAMENTO");

            migrationBuilder.DropTable(
                name: "FINANCEIRO_SINCRONIZACAO");

            migrationBuilder.DropTable(
                name: "IMPORTACAO");

            migrationBuilder.DropTable(
                name: "ORCAMENTO_ENDERECO");

            migrationBuilder.DropTable(
                name: "ORCAMENTO_ITEM_MATERIAL");

            migrationBuilder.DropTable(
                name: "SERVICO");

            migrationBuilder.DropTable(
                name: "ENDERECO");

            migrationBuilder.DropTable(
                name: "ORCAMENTO_ITEM");

            migrationBuilder.DropTable(
                name: "CATEGORIA");

            migrationBuilder.DropTable(
                name: "UNIDADE_MEDIDA");

            migrationBuilder.DropTable(
                name: "ORCAMENTO");

            migrationBuilder.DropTable(
                name: "ORCAMENTO_SESSAO");
        }
    }
}
