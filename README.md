# ☕ Day View
Feito para ajudar qualquer pessoa — principalmente pré-adolescentes — a se organizar e a enxergar o caminho de cada tarefa.

---

## O que o sistema faz

- **Login, cadastro e "esqueci minha senha"** (link por e-mail).
- **Tela 1 – Lista:** lista de atividades (criar, editar, excluir). Cada título aparece **na cor da coluna** em que a atividade está.
- **Tela 2 – Kanban:** 5 colunas fixas — *A Fazer · Iniciado · Revisão · Aguardo · Feito*. Mova as atividades arrastando ou pelo menu do cartão, e registre **data de início, data de fim e observações**.
- **Vários quadros:** crie quantos quiser, com o nome que quiser. Eles ficam no menu à esquerda.
- Toda atividade criada na lista **aparece na hora em "A Fazer"**.
- **Progresso** de cada quadro (quantidade por coluna e % concluído) e **perfil** do usuário.

---

## O que você precisa instalar

1. **.NET 10 SDK** — https://dotnet.microsoft.com/download
2. **Docker Desktop** — https://www.docker.com/products/docker-desktop (é ele que roda o banco de dados)

Para conferir se está tudo instalado, abra o terminal e rode:

```
dotnet --version
docker --version
```

---

## Como rodar (3 passos)

Abra o terminal **dentro da pasta `DayView`** (a que tem o arquivo `docker-compose.yml`).

**1) Ligue o banco de dados** (deixe o Docker Desktop aberto):

```
docker compose up -d
```

**2) Ligue a API e o site:**

```
dotnet run --project src/DayView.Api
```

Na primeira vez ele baixa os pacotes (precisa de internet) e cria as tabelas sozinho.

**3) Abra no navegador:**

| O quê | Endereço |
|---|---|
| **O sistema** (telas) | http://localhost:5000 |
| **Swagger** (documentação da API) | http://localhost:5000/swagger |

Para parar: `Ctrl + C` no terminal da API e, se quiser desligar o banco, `docker compose down`.

---

## Como testar no Swagger

1. Abra http://localhost:5000/swagger.
2. Em **POST /api/auth/cadastro**, clique em *Try it out*, preencha e execute.
3. Em **POST /api/auth/login**, entre com o mesmo e-mail e senha e **copie o `token`** da resposta.
4. Clique no botão **Authorize** (cadeado, no topo), cole **só o token** e confirme.
5. Pronto: agora todas as rotas com cadeado funcionam (quadros, atividades, perfil).

---

## Testes automatizados

```
dotnet test
```

São **22 testes** que usam um banco em memória (não precisam do Docker). Eles conferem as regras de negócio principais:
cadastro e quadro padrão, e-mail único, senha forte, bloqueio de login, redefinição de senha, título obrigatório,
atividade nova em "A Fazer", mover entre colunas, datas, isolamento entre usuários, exclusão de quadros e progresso.

---

## "Esqueci minha senha" sem precisar de e-mail de verdade

Por padrão o e-mail **não é enviado de verdade**: o link de redefinição aparece **no terminal onde a API está rodando**
(procure por `E-MAIL (simulado)`). Copie o link, cole no navegador e crie a nova senha.

Se quiser enviar e-mails de verdade, preencha a seção `Email` do arquivo `src/DayView.Api/appsettings.json`
(`Servidor`, `Porta`, `Usuario`, `Senha`). Enquanto `Servidor` estiver vazio, vale o modo simulado.

---

## Como o código está organizado (arquitetura limpa)

```
DayView/
├── docker-compose.yml          → banco PostgreSQL no Docker
├── src/
│   ├── DayView.Domain/         → o "coração": entidades (Usuario, Quadro, Atividade) e erros
│   ├── DayView.Application/    → regras de negócio (serviços), DTOs e interfaces
│   ├── DayView.Infrastructure/ → detalhes técnicos: banco (EF Core), BCrypt, JWT, e-mail
│   └── DayView.Api/            → controllers REST, Swagger, tratamento de erros e as telas (wwwroot)
└── tests/
    └── DayView.Tests/          → testes automatizados (xUnit)
```

**A regra de ouro:** as camadas de dentro não conhecem as de fora.
`Domain` não depende de nada · `Application` só conhece o `Domain` · `Infrastructure` e `Api` conhecem a `Application`.
Por isso a `Application` só declara *interfaces* (ex.: `IUsuarioRepositorio`) e a `Infrastructure` é quem as implementa.

Fluxo de uma requisição: **Controller → Service (regras) → Repositório (banco)**.

### Onde está cada caso de uso do ERS

| Caso de uso | Onde fica |
|---|---|
| UC1 Autenticação | `AuthService` + `AuthController` |
| UC2 Manutenção de usuário | `UsuarioService` + `UsuariosController` |
| UC3 Atividades (lista) | `AtividadeService` + `AtividadesController` |
| UC4 Quadros | `QuadroService` + `QuadrosController` |
| UC5 Kanban (ver, mover, detalhar, progresso) | `QuadroService`, `AtividadeService` e os dois controllers acima |

---

## Rotas da API

| Método | Rota | O que faz |
|---|---|---|
| POST | `/api/auth/cadastro` | Cria conta (e o quadro "Meu Quadro") |
| POST | `/api/auth/login` | Entra e devolve o token |
| POST | `/api/auth/esqueci-senha` | Pede o link de nova senha |
| POST | `/api/auth/redefinir-senha` | Define a nova senha com o link |
| POST | `/api/auth/logout` | Encerra a sessão |
| GET / PUT / DELETE | `/api/usuarios/eu` | Ver, alterar nome, excluir perfil |
| GET / POST | `/api/quadros` | Listar / criar quadros |
| GET | `/api/quadros/{id}` | Quadro com as 5 colunas e atividades |
| GET | `/api/quadros/{id}/progresso` | Progresso do quadro |
| PUT / DELETE | `/api/quadros/{id}` | Renomear / excluir quadro |
| GET / POST | `/api/atividades` | Listar (`?quadroId=`) / criar atividade |
| GET / PUT / DELETE | `/api/atividades/{id}` | Ver / alterar título / excluir |
| PATCH | `/api/atividades/{id}/coluna` | Mover para outra coluna (0 a 4) |
| PUT | `/api/atividades/{id}/detalhes` | Datas e observações |

Todas, exceto as de `/api/auth/*` (menos o logout), exigem o token de login.

### Respostas de erro

Todos os erros voltam no mesmo formato (*ProblemDetails*), com mensagem em português:

| Código | Quando |
|---|---|
| 400 | Dado inválido ou regra de negócio violada |
| 401 | Não logado, token vencido ou senha errada |
| 404 | Não existe (ou é de outro usuário) |
| 409 | Já existe (e-mail ou nome de quadro repetido) |
| 429 | Login bloqueado por muitas tentativas |
| 503 | Falha ao enviar o e-mail |
| 500 | Erro inesperado (registrado no log) |

---

## Regras de negócio (resumo)

- Senha: mínimo 8 caracteres, com maiúscula, minúscula e número; guardada com **hash BCrypt**.
- Após **5 senhas erradas seguidas**, o login bloqueia por 5 minutos (e +5 a cada nova série de 5).
- Link de nova senha: vale **30 minutos**, **uma única vez**, e só pode ser pedido de novo depois de **5 minutos**.
- Título da atividade é obrigatório (até 100 caracteres). Nome de quadro é obrigatório e **não se repete** (até 50).
- A **data de fim** não pode ser antes da **data de início**. Observações: até 500 caracteres.
- O último quadro **não pode ser excluído**. Excluir um quadro apaga as atividades dele.
- Cada pessoa **só vê os próprios dados**.
- Só guardamos nome ou apelido, e-mail e senha (LGPD).

---

## Simplificações (para explicar na apresentação)

Para o projeto ficar simples, algumas escolhas foram feitas de propósito:

- **Criação das tabelas:** usamos `EnsureCreated`, que cria as tabelas ao iniciar a API. Num projeto de produção o ideal seria usar *migrations* do EF Core.
- **Logout:** o navegador apaga o token; o token também vence sozinho em 60 minutos. Não há "lista negra" de tokens no servidor.
- **Chave do token (JWT):** a que está no `appsettings.json` é só para estudo. Em um sistema real ela ficaria em variável de ambiente.
- **Token no navegador:** fica no `localStorage`, o que é simples e suficiente para este projeto.
- **Senha do banco:** `dayview123`, definida no `docker-compose.yml` e no `appsettings.json` (só para uso local).

---

## Problemas comuns

| Problema | O que fazer |
|---|---|
| `Banco ainda não está pronto...` no terminal | Normal nos primeiros segundos. Se não passar, confira se o Docker Desktop está aberto e rode `docker compose up -d`. |
| `address already in use` na porta 5000 | Outro programa usa a porta. Feche-o ou mude `applicationUrl` em `src/DayView.Api/Properties/launchSettings.json` (e `UrlSite` no `appsettings.json`). |
| `docker compose` não é reconhecido | Atualize o Docker Desktop (ou tente `docker-compose up -d`). |
| A tela abre mas dá "Não foi possível conectar" | A API não está rodando. Rode o passo 2 de novo. |
| Quero apagar todos os dados e recomeçar | `docker compose down -v` e depois `docker compose up -d`. |
