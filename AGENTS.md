# Focus

## Visão do site

O Focus é uma aplicação web local para organizar tarefas pessoais, com prioridades, prazos e histórico.
A página Hoje reúne o plano do dia, as pendências e os próximos vencimentos, com progresso e tempo estimado restante.

## Stack atual

- Frontend em Angular 22, TypeScript 6, HTML e CSS, com Node.js 26 e npm.
- API REST em ASP.NET Core 10 com C# e .NET 10.
- Persistência em JSON, com tarefas e histórico em `api/data/focus.json` por padrão. A opção `FocusDataFile` permite mudar o caminho. Os dados da pasta `api/data/` ficam fora do controle de versão.
- Testes com Vitest no frontend e um projeto de console .NET para verificar regras e persistência.

## Estrutura do projeto

- `web/src/app/` contém as telas Hoje e Tarefas, os modelos e o cliente HTTP da API.
- `web/src/styles.css` contém os estilos globais e `web/public/` contém os arquivos estáticos.
- `web/angular.json` configura o Angular. `web/package.json` declara scripts e dependências, e `web/package-lock.json` registra as versões resolvidas pelo npm. `web/proxy.conf.json` encaminha as chamadas `/api` à API local.
- `api/Program.cs` define as rotas HTTP, `api/FocusService.cs` concentra a validação e as regras de negócio, e `api/Models.cs` define os modelos. `api/FocusStore.cs` contém o contrato `IFocusStore` e a implementação em JSON.
- `web/src/app/app.spec.ts` contém os testes da interface. `tests/Focus.Checks/` contém as verificações de regras de negócio e persistência.
- `README.md` explica como rodar e testar o projeto. `Focus_ERS_Entrega_1_v1.0.docx` contém a especificação da Entrega 1, e `FOCUS_DETALHES_TECNICOS.txt` descreve a implementação atual e a sequência de construção.

## Regras fixas

- Escreva todos os textos do projeto em português do Brasil (pt-BR), incluindo textos da interface, mensagens, documentação e comentários.
- Nunca adicione frameworks, bibliotecas ou dependências sem solicitação explícita do usuário, inclusive para desenvolvimento e testes.
