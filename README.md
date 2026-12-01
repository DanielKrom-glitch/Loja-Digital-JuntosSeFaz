# Loja Digital — pagamentos Pix com Juntos Se Faz

## Descrição e objetivo

Loja de produtos digitais (e-books, cursos, templates) em que o cliente escolhe um produto, informa nome e e-mail e paga via **Pix**. O pagamento é integrado ao gateway **Juntos Se Faz**, em ambiente de **staging (sandbox)**, sem movimentação de dinheiro real.

O objetivo é demonstrar uma aplicação full stack simples e bem estruturada: API REST, persistência, validação, tratamento de erros, integração com gateway externo e documentação.

## Gateway escolhido

**Juntos Se Faz** (`https://www.juntosefaz.com.br/gateway`), usando o ambiente de staging (`https://www.juntosefaz.com.br/gateway/api/v1/`), com autenticação por Bearer token.

## Tecnologias

- ASP.NET Core (.NET 10) — MVC/Razor para as páginas e controllers de API (`/api/...`)
- jQuery + Bootstrap 5 no front-end (AJAX contra a API)
- Entity Framework Core 9 com MySQL 8.4 (provider Pomelo)
- Swagger (Swashbuckle) para documentação da API
- Docker e Docker Compose

## Como executar

### Com Docker (recomendado)

1. Copie `.env.example` para `.env` e preencha `JUNTOSSEFAZ_TOKEN` com o token de staging.
2. Execute: `docker compose up --build`
3. Acesse a loja em `http://localhost:8080` e o Swagger em `http://localhost:8080/swagger`.

### Localmente

1. Suba apenas o banco: `docker compose up -d db` (é necessário ter o `.env` criado, pois o Compose valida as variáveis).
2. Em `LojaDigital/`, configure os segredos:
   ```
   dotnet user-secrets init
   dotnet user-secrets set "JuntosSeFaz:Token" "SEU_TOKEN"
   dotnet user-secrets set "JuntosSeFaz:WebhookSecret" "um-segredo-para-testes"
   ```
3. Execute `dotnet run` e acesse a URL exibida no terminal (`Now listening on: ...`).

As migrations são aplicadas automaticamente na inicialização, e quatro produtos de exemplo são criados.

## Variáveis de ambiente

| Variável | Descrição |
|---|---|
| `JUNTOSSEFAZ_TOKEN` | Token de staging do Juntos Se Faz (obrigatória no Docker) |
| `JUNTOSSEFAZ_WEBHOOK_SECRET` | Segredo para validar o webhook (opcional; sem ele o webhook fica desligado) |
| `DB_PASSWORD` / `DB_ROOT_PASSWORD` | Senhas do MySQL (valores de desenvolvimento por padrão) |

Nenhuma credencial é versionada. O `.env` está no `.gitignore`; use o `.env.example` como modelo.

## Integração com o gateway

- A interface `IPaymentGateway` isola o provedor; `JuntosSeFazGateway` é a implementação, usando `HttpClient` tipado com timeout, token Bearer vindo de configuração e erros convertidos em `GatewayException`.
- **Criação:** `POST /api/payments` valida o pedido, grava o pagamento como `Pending` e chama `POST /pix` no gateway. O código Pix e o id da cobrança são salvos. O preço vem sempre do banco, nunca do cliente.
- **Consulta:** `GET /api/payments/{id}` retorna o status. A tela consulta a cada 4 segundos até o pagamento deixar de estar pendente.
- **Confirmação no sandbox:** o Pix de staging é simulado e não pode ser pago. O botão "Simular pagamento (sandbox)" chama `POST /pix/{id}/approve` do gateway e marca o pedido como pago.
- **Webhook:** `POST /api/webhooks/juntosefaz` valida o header `X-Webhook-Secret` e atualiza o pedido de forma idempotente (só altera pedidos pendentes). A documentação do staging não descreve entrega de webhooks (o recurso `/webhooks` é simulado), então o receptor foi testado manualmente via requisição HTTP, e o formato do payload (`id`, `status`) é uma suposição a confirmar com a documentação de produção.

## Funcionalidades

- Catálogo de produtos digitais
- Checkout com formulário validado (cliente e servidor)
- Geração de cobrança Pix e exibição do código
- Status do pagamento em tempo real (Pendente, Pago, Falhou)
- Histórico de pedidos por e-mail
- API documentada no Swagger
- Tratamento de erros com `ProblemDetails` e feedback visual na interface
- Cadastro e login com autenticação por cookie (HttpOnly, SameSite=Lax); senhas armazenadas com hash PBKDF2 + salt (`PasswordHasher` do ASP.NET Core)
- Pedidos vinculados ao usuário: cada pessoa vê apenas as próprias transações; pedido de outro usuário responde 404
- Idempotência na criação de pagamento: header `Idempotency-Key` (único por usuário); reenvio da mesma tentativa devolve o pagamento existente sem nova cobrança

## API

| Método | Rota | Descrição |
|---|---|---|
| GET | `/api/products` | Lista produtos |
| POST | `/api/payments` | Cria pedido e cobrança Pix |
| GET | `/api/payments/{id}` | Consulta pagamento |
| GET | `/api/payments?email=` | Histórico por e-mail |
| POST | `/api/payments/{id}/simulate-approval` | Sandbox: simula o pagamento |
| POST | `/api/webhooks/juntosefaz` | Receptor de webhook |

## Segurança e decisões

- Credenciais apenas por user-secrets ou variáveis de ambiente
- Validação com DataAnnotations; respostas 400 automáticas pela API
- Exceções inesperadas não expõem detalhes ao cliente
- Webhook protegido por segredo (comparação em tempo constante) e desligado por padrão
- Atualização de status idempotente
- Idempotência na criação de pagamentos: o front envia um header `Idempotency-Key` por tentativa de compra. A mesma chave devolve o pagamento já criado (200) sem nova cobrança, e a mesma chave com dados diferentes retorna 409. Há um índice único no banco como garantia final contra requisições simultâneas.

### Autenticação
Cookie de sessão emitido por `/api/auth/login` e `/api/auth/register`. Rotas `/api/payments` exigem login (401 JSON sem sessão); `/Checkout` e `/Orders` redirecionam para `/Account/Login`. Nome e e-mail do comprador vêm da conta, nunca do corpo da requisição.

## Limitações conhecidas

- O Pix do sandbox é simulado e não pode ser pago de verdade
- Sem autenticação de usuários: o histórico é consultado pelo e-mail
- O pacote `MySqlConnector 2.4.0` (dependência do Pomelo) gera um aviso NU1902 de vulnerabilidade moderada
- Sem limite de tentativas de login (rate limiting) nem recuperação de senha
- Sem token antiforgery nas chamadas POST da API; a proteção contra CSRF depende de `SameSite=Lax`
- Cobranças criadas no gateway sem confirmação local (falha de rede após a criação) não são reconciliadas automaticamente
- O secret do webhook é estático (comparação em tempo constante), não uma assinatura HMAC do payload
- Formato de resposta, unidade do valor e lista de status do gateway foram assumidos a partir da documentação de staging e estão marcados como TODO no código
- Pedidos criados antes da autenticação ficam sem dono

## Uso de inteligência artificial

**Ferramenta:** Claude (Anthropic), em conversa de chat.

**Etapas em que foi usada:**
- Planejamento do escopo e do cronograma do desafio.
- Leitura e interpretação da documentação do gateway (staging, endpoints de Pix, ausência de documentação de webhooks).
- Geração do esqueleto inicial do projeto.
- Diagnóstico de erros de ambiente (versões de pacotes do EF Core/Pomelo, migrations, Docker, PowerShell).

**Trechos desenvolvidos com auxílio de IA:** 
O esqueleto inicial foi gerado pelo Claude: entidades e `DbContext`, DTOs, `PaymentService`, `IPaymentGateway` e `JuntosSeFazGateway`, controllers de API e de MVC, tratamento global de exceções, views Razor, scripts jQuery, `Dockerfile` e `docker-compose.yml`.
Como o prazo era curto, usei a IA para gerar esse esqueleto e depois revisei o código, ajustei a configuração do ambiente (pacotes, migrations, Docker) e testei o comportamento de cada rota: criação de pagamento, simulação de aprovação, consulta de status, histórico por e-mail e webhook (segredo válido, segredo inválido e reenvio idempotente), além da subida do zero com `docker compose`.

A IA não substituiu as decisões técnicas, os testes nem a validação do comportamento esperado: entendo o código entregue e estou preparado para explicar a arquitetura e as escolhas feitas.

**Finalidade:** acelerar a estruturação do projeto dentro do prazo e apoiar a depuração.

**Como o código foi revisado, validado e testado:** O projeto foi compilado e executado localmente; foram testados manualmente a compra, a simulação do Pix, o histórico, o webhook com segredo válido (status alterado para pago), com segredo inválido (401) e reenviado (idempotente); a migration foi gerada e aplicada.

## Testes

Testes automatizados com xUnit para o `PaymentService`, usando um gateway falso e banco em memória (nenhuma chamada real ao gateway):

- criação de pagamento com o preço vindo do banco e e-mail normalizado;
- produto inexistente e falha do gateway (o pagamento fica `Failed`);
- webhook: aprovação, evento repetido (idempotência), evento posterior que não regride o status e cobrança desconhecida;
- simulação de aprovação no sandbox e histórico por e-mail;
- chave de idempotência: mesma chave devolve o mesmo pagamento sem nova cobrança, mesma chave com dados diferentes gera conflito, chaves diferentes ou ausentes criam pagamentos distintos.
22 testes automatizados (pagamentos, webhook, idempotência, autenticação e isolamento entre usuários).

Para executar:

    cd LojaDigital.Tests
    dotnet test
