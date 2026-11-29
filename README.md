# Better Than Yesterday

App para desafios coletivos de hábitos: o check-in do dia é rápido, claro e dá uma sensação de recompensa. Cada membro registra o dia com foto, o grupo avalia, falta vira folga ou multa, e as multas pagas são rateadas no fim.

Este repositório reúne os dois projetos:

| Pasta | Projeto |
|-------|---------|
| `app/` | App React Native (Expo) |
| `backend/` | API .NET 8 (`Bug.BetterThanYesterday.sln`) |

Os comandos abaixo partem da raiz do repositório.

## Pré-requisitos

- Node.js e npm
- .NET 8 SDK
- Cluster MongoDB Atlas (connection string)
- Credenciais AWS com acesso ao bucket S3 das fotos

## API (`backend/`)

### Variáveis de ambiente

A API lê MongoDB, AWS e os client IDs do Google só de variáveis de ambiente. Sem MongoDB e AWS ela não sobe. Sem `GOOGLE_CLIENT_IDS` ela sobe, mas recusa o login. Defina-as no PowerShell, na mesma sessão do `dotnet run`. Se você gravar as variáveis nas configurações de usuário do Windows, abra um terminal novo antes de iniciar a API.

```powershell
$env:MONGODB_CONNECTIONSTRING = "mongodb+srv://USUARIO:SENHA@CLUSTER/..."
$env:AWS_BTY_ACCESS_KEY = "sua-access-key"
$env:AWS_BTY_SECRET_KEY = "sua-secret-key"
$env:AWS_BTY_S3_BUCKET = "better-than-yesterday"
$env:GOOGLE_CLIENT_IDS = "web-client-id.apps.googleusercontent.com,android-client-id.apps.googleusercontent.com,ios-client-id.apps.googleusercontent.com"
```

`GOOGLE_CLIENT_IDS` lista os client IDs OAuth do Google (Web, Android e iOS), separados por vírgula. A API exige `Authorization: Bearer <Google ID token>` em todas as rotas, menos `POST /api/Pix/Webhook`. O token precisa ter e-mail verificado e `aud` igual a um desses client IDs. Sem a variável, a API recusa o login.

Região e nomes dos bancos já estão em `backend/Bug.BetterThanYesterday.API/appsettings.Development.json`:

- `AwsConfig.Region`: `sa-east-1`
- `DatabaseConfig.DatabaseName`: `better-than-yesterday`
- `DatabaseConfig.TestDatabaseName`: `better-than-yesterday-test`

Não commite connection string nem chaves.

### Subir a API

```powershell
dotnet run --project .\backend\Bug.BetterThanYesterday.API\Bug.BetterThanYesterday.API.csproj --urls "http://0.0.0.0:5018"
```

Swagger: `http://localhost:5018/swagger`

### Endpoints

| Método | Caminho | Descrição |
|--------|---------|-----------|
| POST | `/api/Uploads` | Recebe a foto em `multipart/form-data` (campo `photo`, JPG/PNG/WEBP/HEIC, até 5 MB), grava em `uploads/{userId}/` no S3 e devolve `{ fileUrl }` |
| POST | `/api/CheckIns/{checkInId}/Reviews` | Adiciona uma review a um check-in |

### Rotas só de Development

Todas as rotas `/testapi/*` (incluindo `PersistMockData` e `DeleteMockData`) e `PATCH /api/AdminSettings/MoveInTime` só respondem com `ASPNETCORE_ENVIRONMENT=Development` (o perfil padrão do `launchSettings.json`). Em outro ambiente devolvem 404. `MoveInTime` continua exigindo o admin da plataforma.

### CORS (Development)

Libera o servidor de desenvolvimento do Expo (`localhost`, `127.0.0.1` e origens na rede `192.168.*`).

## App (`app/`)

### Variáveis de ambiente

Opcionais. Sem `EXPO_PUBLIC_API_URL`, o app usa `http://<host-do-expo>:5018/api` (ou `http://localhost:5018/api` se o host do Expo não estiver disponível).

Crie um `app/.env.local`, ou exporte no terminal:

```
EXPO_PUBLIC_API_URL=http://localhost:5018/api
EXPO_PUBLIC_API_DEBUG=true
EXPO_PUBLIC_GOOGLE_WEB_CLIENT_ID=web-client-id.apps.googleusercontent.com
```

`EXPO_PUBLIC_GOOGLE_WEB_CLIENT_ID` é o client OAuth do tipo Web. No Android, o app só recebe o ID token do Google se esse valor estiver configurado. No iOS o client já usado pelo app continua valendo.

`EXPO_PUBLIC_API_DEBUG=true` só imprime a URL base da API no console.

Fotos sobem pelo endpoint `POST /api/Uploads`, com o token Google da conta logada. A API confere o tipo pelo conteúdo do arquivo, limita a 5 MB e só aceita no check-in e no perfil fotos enviadas pela própria conta. As credenciais AWS ficam na API, não no app.

### Subir o app

```powershell
cd app
npm install
npx expo start
```

### Build de desenvolvimento

```powershell
cd app
eas build --profile development --platform android
```
