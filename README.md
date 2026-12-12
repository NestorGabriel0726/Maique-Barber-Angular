# Maique Barber (TCC)

Front Angular + API ASP.NET Core + PostgreSQL. Branch de trabalho: `testes-tcc`.

## Pré-requisitos

- Node.js 20+
- .NET SDK 10
- PostgreSQL 16+ (banco descartável de desenvolvimento)

## Banco local (descartável)

```bash
sudo -u postgres psql -c "CREATE USER maique WITH PASSWORD 'maique_dev_only' CREATEDB;"
sudo -u postgres psql -c "CREATE DATABASE maique_barber OWNER maique;"
sudo -u postgres psql -d maique_barber -c "GRANT ALL ON SCHEMA public TO maique;"
```

A connection string de desenvolvimento fica em `api/MaiqueBarber.Api/appsettings.Development.json` (somente local). Em produção use variáveis de ambiente / User Secrets — nunca commit secrets reais.

## API

```bash
export DOTNET_ROOT="$HOME/.dotnet"   # se instalou via script
export PATH="$DOTNET_ROOT:$DOTNET_ROOT/tools:$PATH"
cd api/MaiqueBarber.Api
dotnet ef database update   # ou deixe o seed aplicar Migrate no startup
ASPNETCORE_ENVIRONMENT=Development dotnet run
```

Swagger: [http://127.0.0.1:5080/swagger](http://127.0.0.1:5080/swagger)

### Contas fictícias (seed opt-in)

O seed **não** roda por padrão. Em produção (`Demo:Enabled=false`) as migrations sobem o schema vazio, sem contas.

Para demo local, use `ASPNETCORE_ENVIRONMENT=Development` (já com `Demo:Enabled=true` em `appsettings.Development.json`) ou defina `Demo__Enabled=true` + e-mails/senhas via env/User Secrets.

| Papel    | E-mail                     | Senha (só Development) |
|----------|----------------------------|------------------------|
| Barbeiro | maique@barber.com          | Demo@123456            |
| Cliente  | cliente.demo@maique.barber | Demo@123456            |

### Testar os 4 verbos no Swagger

1. `POST /api/auth/login` → Authorize com o JWT  
2. **GET** `/api/servicos`  
3. **PUT** `/api/clientes/me` `{ "nome": "...", "telefone": "(71) 98888-0000" }`  
4. **POST** `/api/agendamentos` com `servicoId`, `data` (yyyy-MM-dd), `horario` (HH:mm), `telefoneContato`  
5. **DELETE** `/api/agendamentos/{id}` (soft cancel; histórico permanece)

Rotas extras: `GET /api/disponibilidade`, `GET /api/agendamentos`, `GET /api/barbeiro/agenda?data=`, `PATCH /api/barbeiro/agendamentos/{id}/status`.

## Front Angular

```bash
npm install
npm start
```

App: [http://localhost:4200](http://localhost:4200)  
A URL da API está em `src/environments/environment.development.ts`.

## Testes

```bash
# API
cd api && dotnet test

# Angular
npm test -- --watch=false
npm run build
```

## Observações

- Hospedagem (Firebase/Render/Neon) fica para etapa futura — não criar serviços nesta fase.
- Visual da landing e identidade da marca preservados.
- Não migrar contas do `localStorage` antigo.
