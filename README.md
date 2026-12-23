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

### Serviços e preços

No painel do titular, abra **Serviços e preços** para adicionar, editar ou excluir serviços do catálogo. A página inicial lê o catálogo público (`GET /api/servicos/catalogo`) e o agendamento usa `GET /api/servicos` com login. O titular pode criar (`POST /api/barbeiro/servicos`), editar (`PUT /api/barbeiro/servicos/{id}`) e desativar (`DELETE /api/barbeiro/servicos/{id}`). A exclusão remove o serviço das novas reservas sem apagar a linha do banco ou alterar reservas existentes.

O catálogo novo vale para as próximas reservas. As já feitas guardam nome, preço e duração próprios. Ao subir a API, a migration preenche as reservas anteriores com nome e preço do catálogo vigente (não havia edição na aplicação) e calcula a duração pelos horários gravados.

### Horários e folgas

No painel, o barbeiro pode mudar o expediente semanal e registrar folgas por data. Para almoço ou outro intervalo, divida o expediente em dois períodos. Um dia sem períodos fica fechado. Se uma alteração conflitar com uma reserva existente, a API retorna `409` e mantém a reserva e os horários anteriores.

A seção de contato da página inicial mostra o expediente registrado. O agendamento usa esse expediente e considera as folgas; o motivo da folga é visível apenas no painel. O horário usado é o de Salvador (`America/Bahia`).

## Front Angular

```bash
npm install
npm start
```

App: [http://localhost:4200](http://localhost:4200)  
A URL da API está em `src/environments/environment.development.ts` (PC local → `http://127.0.0.1:5080`).

### Ensaio Wi-Fi (dois aparelhos)

Objetivo: cliente no celular e barbeiro no PC, mesma API/Postgres **só no loopback do PC**. O Angular escuta na Wi-Fi e encaminha `/api` para a API local — o celular **não** fala com a porta 5080 nem com o Postgres.

1. Suba o Postgres descartável e a API (só `127.0.0.1:5080`), como nas seções acima.
2. No Windows (recomendado para o ensaio):

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\ensaio-wifi.ps1
```

   Ou no Linux/macOS:

```bash
chmod +x scripts/ensaio-wifi.sh
./scripts/ensaio-wifi.sh
```

3. URLs:
   - Celular (mesma Wi-Fi do PC): `http://<IP-do-PC>:4200/login`
   - PC (barbeiro): `http://127.0.0.1:4200/login`
4. Contas fictícias (seed Development): ver tabela acima.
5. Fluxo: cliente cria reserva → barbeiro vê a mesma e muda o status → cliente atualiza e confere.

O `npm start` normal **não** muda: o ensaio usa `npm run start:ensaio` (configuration `ensaio` + `proxy.conf.json`). Sem deploy, sem Firebase, sem GitHub Pages nesta etapa.

## Como a API está organizada

- `Controllers`: recebem as requisições e entregam as respostas HTTP.
- `Services`: separam autenticação, perfil, catálogo, disponibilidade e agendamento. É aqui que ficam as regras, como o prazo para cancelar.
- `Data/Repositories`: concentram as consultas, a gravação e as transações do PostgreSQL. A trava usada para concluir ou cancelar uma reserva continua na mesma transação da alteração.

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
