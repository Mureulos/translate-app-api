# Segurança da Translate App API

Estado de cada item do checklist de segurança antes do deploy (dezembro de 2026).
Legenda: ✅ feito no código · 🟡 feito, mas depende de configuração no painel · 📄 processo documentado

| Item | Estado | Onde / como |
|---|---|---|
| OWASP Top 10 | ✅ | Tabela abaixo |
| HTTPS | ✅🟡 | Render e Netlify servem só HTTPS. A API usa `ForwardedHeaders` (enxerga o HTTPS do proxy), HSTS de 1 ano e redireciona HTTP→HTTPS. |
| Senhas com hash | ✅ | BCrypt custo 12 (`PasswordHasherService`). Política: 8 a 72 bytes, letra + número. |
| MFA | ✅ | TOTP (Google Authenticator, Authy...): `POST /api/auth/mfa/setup`, `/enable`, `/disable`. Com MFA ligado o login pede `mfaCode`. Código não pode ser reutilizado. |
| Rate limit | ✅ | Global 120/min por usuário ou IP; login/cadastro 10/min por IP; tradução 20/min; upload 5/min. Resposta 429 com `Retry-After`. Ajustável em `RateLimiting:*`. |
| Bloqueio de força bruta | ✅ | 5 senhas erradas seguidas bloqueiam a conta por 15 min (`Security:*`). |
| Validação de inputs | ✅ | DataAnnotations em todos os DTOs (tamanho, e-mail, faixa de ids, senha). `[ApiController]` devolve 400 automático. |
| Sanitização de dados | ✅ | `InputSanitizer`: normaliza Unicode e remove caracteres de controle. A API só devolve JSON e o Angular escapa HTML (sem `innerHTML`). |
| SQL Injection | ✅ | Todo acesso ao banco é via EF Core/LINQ (parametrizado). O único SQL cru é o seed fixo de idiomas, sem entrada do usuário. |
| Migrations | ✅ | EF Core Migrations, aplicadas no start (`Database:MigrateOnStartup`). Nova: `AddUserMfa`. |
| Rollback | 📄 | [MIGRATIONS-E-ROLLBACK.md](MIGRATIONS-E-ROLLBACK.md) |
| Controle de acesso | ✅ | Todas as rotas de usuário exigem login. Cada um só acessa a própria conta (`/api/user/me`) e as próprias traduções. Listar/apagar outras contas só com papel `Admin`. |
| Expiração de sessão | ✅ | JWT de 60 min, sem tolerância de relógio. Logout revoga o token na hora (lista de revogação no Redis). O front desloga sozinho quando expira. |
| Secrets fora do código | ✅🟡 | Nenhum segredo no repositório (gitleaks no CI). Local: `.env` (modelo em `.env.example`). Produção: variáveis do Render. A API não sobe se faltar segredo ou se ele for fraco. |
| CORS | ✅🟡 | Só as origens de `Cors__AllowedOrigins`, só os métodos e cabeçalhos usados. Obrigatório fora do ambiente local. |
| Logs de segurança | ✅ | Categoria `Security`, em JSON: login ok/falho, bloqueio, MFA, logout, 403, JWT rejeitado, rate limit. Nunca grava senha, token ou e-mail em texto (só hash). |
| Backup automático | ✅🟡 | GitHub Action diária com `pg_dump` criptografado (AES-256), guardado 30 dias. Precisa dos segredos `DATABASE_URL` e `BACKUP_PASSPHRASE`. Mais o histórico de restauração do Neon. |
| Criptografia de dados sensíveis | ✅ | Segredo do MFA cifrado com AES-256-GCM (`Encryption__Key`). Senhas com hash. Banco e Redis com TLS (`sslmode=require`, `ssl=True`). |
| Dependências atualizadas | ✅ | Pacotes no último patch do .NET 9, zero vulnerabilidades conhecidas. Dependabot semanal e CI que falha se aparecer pacote vulnerável. |
| Monitoramento | ✅🟡 | `/health` (API de pé, usado pelo Render) e `/health/ready` (banco + Redis). Ligue um monitor externo grátis (ex.: UptimeRobot) em `/health/ready`. |
| Plano de recuperação | 📄 | [PLANO-DE-RECUPERACAO.md](PLANO-DE-RECUPERACAO.md) |

## OWASP Top 10 (2021)

| Risco | O que foi feito |
|---|---|
| A01 Quebra de controle de acesso | `[Authorize]` nas rotas de usuário, política `Admin`, filtro por dono ao apagar tradução (antes apagar uma tradução apagava a **conta** do usuário). |
| A02 Falhas criptográficas | HTTPS + HSTS, BCrypt 12, AES-256-GCM, JWT HS256 com chave ≥ 256 bits e algoritmo fixo. |
| A03 Injeção | EF Core parametrizado, validação de entrada, upload checa assinatura do arquivo (magic bytes) e usa nome aleatório no disco. |
| A04 Design inseguro | Troca de e-mail/senha exige senha atual; MFA; bloqueio por tentativas; limite de cota da IA. |
| A05 Configuração incorreta | Cabeçalhos de segurança (CSP, nosniff, frame DENY...), sem cabeçalho `Server`, erros 500 sem stack trace, validação de configuração no start, container sem root. |
| A06 Componentes vulneráveis | Pacotes atualizados, Dependabot, CI com `dotnet list package --vulnerable`. |
| A07 Falhas de autenticação | Rate limit, bloqueio, MFA, política de senha, tempo constante quando o e-mail não existe, revogação no logout. |
| A08 Integridade de software e dados | Build no CI, Docker multi-stage, migrations versionadas. |
| A09 Falhas de log e monitoramento | Logs de segurança estruturados e health checks. |
| A10 SSRF | A API não busca URLs vindas do usuário; a URL da IA vem só da configuração. |

## Como dar papel de administrador

Não existe rota para isso (de propósito). Rode no banco (console SQL do Neon):

```sql
UPDATE "Users" SET "Role" = 'Admin' WHERE "Email" = 'seu-email@exemplo.com';
```

O papel vale a partir do próximo login.

## Riscos conhecidos (aceitos por enquanto)

- **Token no `localStorage` do navegador.** Um XSS conseguiria lê-lo. Mitigado pela CSP restritiva no Netlify e pelo token curto (60 min). Mover para cookie `HttpOnly` exigiria API e front no mesmo domínio.
- **Cadastro diz se o e-mail já existe** (409). Facilita descobrir e-mails cadastrados; mitigado pelo rate limit de 10/min.
- **Se o Redis (Upstash) for perdido**, tokens revogados voltam a valer até expirar (no máximo 60 min) e os bloqueios por tentativa zeram.
