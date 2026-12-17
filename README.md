# 🌐 Translate App · API

![.NET](https://img.shields.io/badge/.NET_9-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)
![C#](https://img.shields.io/badge/C%23-239120?style=for-the-badge&logo=csharp&logoColor=white)
![PostgreSQL](https://img.shields.io/badge/PostgreSQL-4169E1?style=for-the-badge&logo=postgresql&logoColor=white)
![Redis](https://img.shields.io/badge/Redis-DC382D?style=for-the-badge&logo=redis&logoColor=white)
![Docker](https://img.shields.io/badge/Docker-2496ED?style=for-the-badge&logo=docker&logoColor=white)

Back-end do **Translate App**: uma API REST em **ASP.NET Core (.NET 9)** que traduz textos e arquivos com IA, guarda o histórico de cada usuário e cuida da autenticação (JWT + verificação em duas etapas).

> 🚀 **Demo:** [mureulos-translate-app.netlify.app](https://mureulos-translate-app.netlify.app) · API: [translate-app-api-1k1x.onrender.com](https://translate-app-api-1k1x.onrender.com/health)
>
> 🔗 Front-end: [translate-app-web](https://github.com/Mureulos/translate-app-web)

## 📑 Sumário

- [Sobre o projeto](#-sobre-o-projeto)
- [Telas](#-telas)
- [Funcionalidades](#-funcionalidades)
- [Tecnologias](#-tecnologias)
- [Estrutura do projeto](#-estrutura-do-projeto)
- [Pré-requisitos](#-pré-requisitos)
- [Como rodar localmente](#-como-rodar-localmente)
- [Configuração](#-configuração)
- [Endpoints](#-endpoints)
- [Deploy](#-deploy)
- [Segurança](#-segurança)
- [Limitações conhecidas](#-limitações-conhecidas)
- [Projetos relacionados](#-projetos-relacionados)
- [Licença](#-licença)

## 📖 Sobre o projeto

O Translate App é dividido em dois repositórios:

```
translate-app-web (Angular)  ──HTTP/JSON──▶  translate-app-api (.NET)
                                                 ├─ PostgreSQL  → usuários, idiomas, histórico e memória de traduções
                                                 ├─ Redis       → cache de traduções
                                                 └─ IA          → Ollama (local) ou API compatível com OpenAI (Gemini)
```

Cada tradução segue esta ordem: primeiro o **cache no Redis**, depois a **memória de traduções no banco** e, só se nada for encontrado, a **IA**. Assim, textos repetidos não geram uma nova chamada ao modelo.

## 📸 Telas

**Tradução de texto**

![Tradução de texto](docs/screenshots/traducao.jpg)

**Histórico de traduções salvas**

![Histórico de traduções salvas](docs/screenshots/historico.jpg)

<details>
<summary><b>Mais telas: login e verificação em duas etapas</b></summary>

<br>

![Tela de login](docs/screenshots/login.jpg)

![Configuração do 2FA](docs/screenshots/2fa.jpg)

</details>

<sub>Prints com dados de exemplo. A chave de 2FA mostrada é fictícia.</sub>

## ✨ Funcionalidades

- **Contas de usuário:** cadastro, login com JWT, logout com revogação do token e senhas com BCrypt.
- **Verificação em duas etapas (2FA):** código TOTP de app autenticador, com o segredo criptografado no banco (AES-256-GCM).
- **Tradução de texto** entre os idiomas cadastrados (pt, en, es, it, de, fr).
- **Tradução de arquivos** `.txt`, `.pdf`, `.png`, `.jpg` e `.jpeg` (até 5 MB). O texto é extraído (OCR com Tesseract para imagens) e traduzido.
- **Histórico:** salvar, listar e excluir traduções da própria conta.
- **Perfil:** ver, editar e excluir a própria conta. Rotas de administração para o papel `Admin`.
- **Proteções:** rate limiting por rota, bloqueio após senhas erradas, health checks.

## 💻 Tecnologias

| Categoria | Tecnologia |
|---|---|
| Linguagem / Runtime | C# · .NET 9 |
| Framework web | ASP.NET Core Web API |
| Padrões | Clean Architecture · CQRS · Mediator ([MediatR](https://github.com/jbogard/MediatR)) |
| Banco de dados | PostgreSQL 16 · Entity Framework Core 9 (Npgsql) |
| Cache | Redis (`StackExchangeRedis`) |
| IA | [Ollama](https://ollama.com) via [OllamaSharp](https://github.com/awaescher/OllamaSharp) (padrão: `translategemma:4b`) ou qualquer API compatível com OpenAI (Gemini, Groq, OpenRouter) |
| OCR | Tesseract |
| Segurança | JWT Bearer · BCrypt.Net-Next · Otp.NET (TOTP) |
| Infraestrutura | Docker · Docker Compose · Render · Neon · Upstash |
| CI | GitHub Actions (verificações de segurança e backup diário do banco) |

## 🗂 Estrutura do projeto

```
translate-app-api/             → Apresentação: controllers, segurança, Program.cs
translate-app.application/     → Casos de uso (commands/queries e handlers do MediatR)
translate-app.domain/          → Entidades, interfaces e regras de domínio
translate-app.Infrastructure/  → EF Core, repositórios, migrations, IA, cache, OCR
init-db/                       → Carga inicial do banco (idiomas)
docs/                          → Segurança, migrations e plano de recuperação
.github/workflows/             → security.yml e backup.yml
```

## 🧰 Pré-requisitos

- **Com Docker (recomendado):** [Docker](https://docs.docker.com/get-docker/) com Compose v2 e cerca de 5 GB livres (imagens + modelo de IA).
- **Sem Docker:** [.NET SDK 9](https://dotnet.microsoft.com/download), PostgreSQL, Redis e Ollama rodando, e a ferramenta `dotnet-ef` para as migrations.

## 🚀 Como rodar localmente

### Com Docker Compose (recomendado)

1. Clone o repositório:
   ```bash
   git clone https://github.com/Mureulos/translate-app-api.git
   cd translate-app-api
   ```
2. Crie o `.env` com os segredos locais (ele não vai para o Git):
   ```bash
   cp .env.example .env
   # preencha POSTGRES_PASSWORD, Jwt__Key e Encryption__Key
   # gere valores com: openssl rand -base64 48
   ```
3. Suba API, PostgreSQL, Redis e Ollama:
   ```bash
   docker compose up -d --build
   ```
4. Baixe o modelo de tradução (só na primeira vez; fica salvo no volume `ollama_data`):
   ```bash
   docker exec translate-app-ollama ollama pull translategemma:4b
   ```

A API fica em `http://localhost:8080`. As migrations rodam sozinhas ao iniciar.

| Serviço | Container | Porta no host |
|---|---|---|
| API | `translate-app.api` | `8080` |
| PostgreSQL | `translate-app-postgres` | `5433` |
| Redis | `translate-app-redis` | `6379` |
| Ollama | `translate-app-ollama` | `11434` |

Comandos úteis:

```bash
docker compose ps                          # status dos serviços
docker compose logs -f translate-app.api   # logs da API
docker compose up -d --build               # reconstrói a API após mudar o código
docker compose down                        # para tudo (mantém os dados)
docker compose down -v                     # para tudo e apaga banco, cache e modelos
```

### Sem Docker

1. Suba só as dependências (ou use instalações locais):
   ```bash
   docker compose up -d postgres redis ollama
   ```
2. Copie `.env.example` para `.env` e preencha a connection string, o Redis, `Jwt__Key` e `Encryption__Key`. O `dotnet run` lê esse arquivo.
3. Restaure, aplique as migrations e rode:
   ```bash
   dotnet restore
   dotnet ef database update --project translate-app.Infrastructure --startup-project translate-app-api
   dotnet run --project translate-app-api
   ```

## 🔧 Configuração

As opções vêm do `appsettings.json` ou de variáveis de ambiente (use `__` como separador, ex.: `Jwt__Key`).

| Chave | Obrigatória | Descrição | Exemplo |
|---|---|---|---|
| `ConnectionStrings:DefaultConnection` | ✅ | Conexão com o PostgreSQL | `Host=localhost;Port=5433;Database=translate_app_db;Username=admin;Password=...` |
| `ConnectionStrings:Redis` | ✅ | Endereço do Redis | `localhost:6379` |
| `Jwt:Key` | ✅ | Chave do JWT (mín. 32 bytes). A API não sobe sem ela | — |
| `Encryption:Key` | ✅ | Chave que criptografa o segredo do 2FA (mín. 32 caracteres, diferente do `Jwt:Key`) | — |
| `Jwt:Issuer` / `Jwt:Audience` | | Emissor e audiência do token | `translate-app-api` / `translate-app-web` |
| `Jwt:ExpirationInMinutes` | | Duração da sessão | `60` |
| `Cors:AllowedOrigins` | | Origens do front, separadas por vírgula | `http://localhost:4200` |
| `AI:Provider` | | `Ollama` (padrão) ou `OpenAICompatible` | `OpenAICompatible` |
| `Ollama:Url` / `Ollama:Model` | | Servidor e modelo do Ollama | `http://localhost:11434` / `translategemma:4b` |
| `AI:BaseUrl` / `AI:Model` / `AI:ApiKey` | | Provedor compatível com OpenAI (só com `OpenAICompatible`) | `https://generativelanguage.googleapis.com/v1beta/openai/` |
| `Mfa:Issuer` | | Nome exibido no app autenticador | `Translate App` |
| `RateLimiting:*` | | Limites por minuto: `GlobalPerMinute`, `AuthPerMinute`, `TranslatePerMinute`, `UploadPerMinute` | `10` |
| `Security:MaxFailedLogins` / `Security:LockoutMinutes` | | Bloqueio após senhas erradas | `5` / `15` |
| `Database:MigrateOnStartup` | | Aplica as migrations ao iniciar | `true` |
| `TranslationCache:TtlSeconds` | | Tempo de vida do cache | `3600` |

> ⚠️ Nunca faça commit do `.env` nem coloque segredos no `docker-compose.yaml` ou no `render.yaml`.

## 📡 Endpoints

Base: `/api`. Rotas marcadas com 🔒 exigem o header `Authorization: Bearer <token>`. Exemplos prontos em [`translate-app-api/translate-app.Api.http`](translate-app-api/translate-app.Api.http).

| Método | Rota | Descrição |
|---|---|---|
| `POST` | `/auth/signin` | Cria uma conta |
| `POST` | `/auth/login` | Login. Com 2FA ativo, responde `mfaRequired: true` e deve ser repetido com `mfaCode` |
| `POST` | `/auth/logout` 🔒 | Revoga o token atual |
| `POST` | `/auth/mfa/setup` 🔒 | Gera a chave do app autenticador |
| `POST` | `/auth/mfa/enable` 🔒 | Ativa o 2FA com `{ "code": "123456" }` |
| `POST` | `/auth/mfa/disable` 🔒 | Desativa o 2FA |
| `GET` | `/language` · `/language/{id}` | Lista os idiomas / busca um idioma |
| `POST` | `/translation` | Traduz um texto |
| `POST` | `/translation/from-file` 🔒 | Extrai e traduz um arquivo (multipart, até 5 MB) |
| `POST` | `/translation/save` 🔒 | Salva uma tradução no histórico |
| `GET` | `/translation/save` 🔒 | Lista o histórico |
| `DELETE` | `/translation/save/{id}` 🔒 | Exclui uma tradução do histórico |
| `GET` `PUT` `DELETE` | `/user/me` 🔒 | Perfil do usuário logado |
| `GET` | `/user` · `/user/{id}` · `/user/by-email/{email}` 🔒 | Administração: lista e busca usuários (papel `Admin`) |
| `DELETE` | `/user/{id}` 🔒 | Administração: exclui um usuário (papel `Admin`) |

Health checks (fora de `/api`): `GET /health` (API de pé) e `GET /health/ready` (banco e Redis).

## 🚢 Deploy

A API roda no plano gratuito com o Blueprint [`render.yaml`](render.yaml):

| Parte | Serviço | Observação |
|---|---|---|
| API | [Render](https://render.com) (Web Service via `Dockerfile`) | Dorme após 15 min sem uso e leva ~1 min para acordar |
| Banco | [Neon](https://neon.com) (PostgreSQL) | Migrations rodam ao iniciar |
| Cache | [Upstash](https://upstash.com) (Redis) | Formato: `<host>.upstash.io:6379,password=<senha>,ssl=True,abortConnect=False` |
| IA | Google Gemini (camada gratuita) | `AI:Provider=OpenAICompatible` |

No Render, preencha no painel as variáveis marcadas com `sync: false` no `render.yaml` (banco, Redis, modelo e chave da IA, CORS). `Jwt__Key` e `Encryption__Key` são gerados pelo próprio Render.

## 🔒 Segurança

- Checklist completo e OWASP: [docs/SEGURANCA.md](docs/SEGURANCA.md)
- Migrations e rollback: [docs/MIGRATIONS-E-ROLLBACK.md](docs/MIGRATIONS-E-ROLLBACK.md)
- Backup e recuperação: [docs/PLANO-DE-RECUPERACAO.md](docs/PLANO-DE-RECUPERACAO.md)

Pontos importantes:

- O backup diário (`backup.yml`) precisa dos secrets `DATABASE_URL` e `BACKUP_PASSPHRASE` no GitHub. O dump sai criptografado porque o repositório é público.
- Não troque o `Encryption__Key` sem antes desativar o 2FA dos usuários: o segredo antigo deixaria de abrir.
- O papel `Admin` só é dado direto no banco: `UPDATE "Users" SET "Role" = 'Admin' WHERE "Email" = '...';`

## 🚧 Limitações conhecidas

- **OCR no deploy:** a imagem Docker não instala o Tesseract nem os arquivos de idioma (`tessdata`), então a tradução de imagens e PDFs só funciona onde o Tesseract estiver instalado.
- **Cold start:** no plano gratuito do Render, a primeira requisição após um tempo parado demora cerca de 1 minuto.
- **Sem testes automatizados** e sem documentação OpenAPI/Swagger por enquanto.

## 🔗 Projetos relacionados

- [translate-app-web](https://github.com/Mureulos/translate-app-web): front-end em Angular que consome esta API.

## 📄 Licença

Projeto de estudo, distribuído sob a licença **MIT**.
