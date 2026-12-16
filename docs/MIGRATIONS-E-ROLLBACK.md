# Migrations e rollback

## Como as migrations rodam

A API aplica as migrations pendentes ao iniciar (`Database__MigrateOnStartup=true`, padrão).
Para controlar na mão (por exemplo, numa mudança arriscada), coloque `Database__MigrateOnStartup=false`
no Render e aplique o script SQL você mesmo.

Criar uma migration nova (na raiz do repositório):

```bash
dotnet tool install --global dotnet-ef --version 9.0.23   # uma vez
dotnet ef migrations add NomeDaMudanca --project translate-app.Infrastructure --startup-project translate-app.Infrastructure
```

Gerar o SQL que será aplicado (bom para revisar antes do deploy):

```bash
dotnet ef migrations script --idempotent --project translate-app.Infrastructure --startup-project translate-app.Infrastructure -o migrate.sql
```

## Antes de um deploy com migration

1. Faça um backup na hora: aba **Actions > Database backup > Run workflow** (ou crie um *branch* no Neon, que é uma cópia instantânea).
2. Prefira migrations que **só adicionam** (coluna nova nula ou com padrão). Elas permitem voltar o código sem voltar o banco.
3. Faça o deploy e confira `/health/ready`.

## Rollback

### Só o código deu problema (o mais comum)

No Render: **Events > deploy anterior > Rollback**. Se a migration nova só adicionou colunas (como `AddUserMfa`), o código antigo funciona com o banco novo e não precisa mexer no banco.

### Precisa desfazer a migration

Gere o SQL de volta para a migration anterior e rode no console SQL do Neon:

```bash
# Ex.: desfazer AddUserMfa voltando para AddTranslationRecordMemory
dotnet ef migrations script AddUserMfa AddTranslationRecordMemory \
  --project translate-app.Infrastructure --startup-project translate-app.Infrastructure -o rollback.sql
```

Ou direto, apontando para o banco:

```bash
ConnectionStrings__DefaultConnection="<string do Neon>" \
dotnet ef database update AddTranslationRecordMemory --project translate-app.Infrastructure --startup-project translate-app.Infrastructure
```

Depois faça o rollback do código no Render. Atenção: o `Down` de uma migration pode apagar colunas e os dados delas
(no caso do MFA, os usuários perdem o MFA configurado).

### Dados corrompidos

Use a restauração do Neon (voltar o banco a um ponto no tempo) ou o backup diário. Passo a passo em
[PLANO-DE-RECUPERACAO.md](PLANO-DE-RECUPERACAO.md).
