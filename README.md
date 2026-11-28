# Focus — Entrega 1

Aplicação local de tarefas baseada em `Focus_ERS_Entrega_1_v1.0.docx`. O frontend usa Angular 22 e a API usa ASP.NET Core 10. Nesta versão, a persistência usa um arquivo JSON; não é necessário instalar PostgreSQL.

## Estrutura

- `api/`: API, regras de negócio e armazenamento JSON.
- `web/`: interface Angular, com as páginas Hoje e Tarefas.
- `tests/Focus.Checks/`: verificações de domínio e persistência.
- `api/data/focus.json`: dados locais, criado automaticamente após a primeira alteração.

## Rodar localmente no Windows

1. Instale o **.NET SDK 10** e o **Node.js 26** (com npm). Confira em um terminal PowerShell: `dotnet --version`, `node --version` e `npm --version`.
2. Abra um primeiro terminal e execute:

   ```powershell
   cd <pasta raiz do projeo>\api
   dotnet run --no-launch-profile
   ```


   A API responde em `http://127.0.0.1:5050`. Para conferir, abra `http://127.0.0.1:5050/api/health`.
3. Abra um segundo terminal e execute:

   ```powershell
   cd <pasta raiz do projeto>\web
   npm ci
   npm start
   ```
4. Abra `http://127.0.0.1:4200` no navegador. Mantenha os dois terminais abertos enquanto usar o Focus. Para encerrar, pressione `Ctrl+C` em cada um.

O servidor Angular encaminha `/api` para a API local. Ambos escutam apenas na interface local do computador.

## Testar

```powershell
dotnet run --project <pasta raiz do progeto>\tests\Focus.Checks\Focus.Checks.csproj
cd <pasta raiz do pojeto>\web
npm test -- --watch=false
npm run build
```

## Dados e backup

O arquivo `api/data/focus.json` contém tarefas e eventos juntos. Ele fica fora do controle de versão. Para fazer backup, encerre a API e copie esse arquivo para um local seguro. Para restaurar, encerre a API, substitua o arquivo pela cópia e inicie a API novamente. A API cria o arquivo na primeira alteração; se ainda não houver tarefas, a ausência do arquivo é normal.

Pode-se definir `FocusDataFile` nas configurações da API para usar outro caminho. `FocusStore.cs` concentra a persistência, de forma que a futura implementação com PostgreSQL possa substituir esse módulo sem alterar as telas ou as regras de negócio.

## Escopo

Inclui criação, consulta, edição, conclusão, reabertura, arquivamento, restauração, exclusão com confirmação, filtros, histórico, classificação da página Hoje, progresso diário e tempo restante. A aplicação foi feita para um único usuário local, sem login, sincronização, notificações ou planejamento automático, conforme a Entrega 1.
