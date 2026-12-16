# Plano de recuperação de desastres

Projeto pessoal em planos gratuitos, então as metas são modestas:

- **RPO** (quanto dado posso perder): até 24 h pelo backup diário, ou minutos pela restauração do Neon dentro da janela do plano.
- **RTO** (quanto tempo fora do ar): até 2 h.

## Onde está cada coisa

| Peça | Serviço | Como recuperar |
|---|---|---|
| Código | GitHub | O próprio repositório. |
| API | Render (Docker, `render.yaml`) | Redeploy ou *Blueprint* novo a partir do repositório. |
| Front | Netlify | Redeploy a partir do repositório `translate-app-web`. |
| Banco | Neon Postgres | Restauração no tempo do Neon, ou backup diário criptografado (GitHub Actions). |
| Cache / revogação de tokens | Upstash Redis | Não precisa de backup: é recriado sozinho. |
| Segredos | Painel do Render, Secrets do GitHub, gerenciador de senhas | Ver “Segredos” abaixo. |

Guarde **fora** do GitHub e do Render (num gerenciador de senhas): `BACKUP_PASSPHRASE`, `Encryption__Key`
e os acessos às contas do Neon, Render, Netlify, Upstash e Google AI Studio.

## Cenários

### 1. API fora do ar
1. Veja `/health` e `/health/ready` e os logs no painel do Render.
2. Se começou depois de um deploy: **Rollback** no Render ([MIGRATIONS-E-ROLLBACK.md](MIGRATIONS-E-ROLLBACK.md)).
3. Se `/health/ready` falha: veja o status do Neon e do Upstash.

### 2. Banco apagado ou corrompido
**Opção A, restauração do Neon (mais rápida):** no painel do Neon, *Restore* para um momento antes do problema.

**Opção B, backup diário:**
1. GitHub > Actions > *Database backup* > execução escolhida > baixe o artefato.
2. Descriptografe e restaure:
   ```bash
   gpg --batch --passphrase "$BACKUP_PASSPHRASE" -o backup.dump -d translate-app-AAAAMMDDTHHMMSSZ.dump.gpg
   pg_restore --clean --if-exists --no-owner --dbname "$DATABASE_URL" backup.dump
   ```
3. Confira `/health/ready` e faça login no app.

### 3. Vazamento de segredo
1. **Jwt__Key:** gere outra no Render e faça redeploy. Todo mundo é deslogado (esperado).
2. **Senha do banco:** troque no Neon, atualize `ConnectionStrings__DefaultConnection` no Render e `DATABASE_URL` no GitHub.
3. **Redis / chave da IA:** gere outra no Upstash / Google AI Studio e atualize no Render.
4. **Encryption__Key:** não dá para só trocar (os segredos de MFA ficam ilegíveis). Troque e peça para os usuários reconfigurarem o MFA:
   `UPDATE "Users" SET "MfaEnabled" = false, "MfaSecret" = NULL;`
5. Procure acessos estranhos nos logs `Security` do Render.

### 4. Conta de usuário invadida
1. Desligue o MFA e force nova senha pelo banco, ou apague a conta (`DELETE /api/user/{id}` como Admin).
2. Peça ao usuário para trocar a senha e reativar o MFA.

## Teste do plano

A cada 3 meses: baixe o último backup, restaure num *branch* do Neon e confira se os dados estão lá.
Anote aqui a data do último teste: _ainda não testado_.
