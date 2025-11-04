# API WebMail - Configuração de Variáveis de Ambiente

Este projeto utiliza o `appsettings.json` para armazenar as configurações de e-mail. Contudo, por segurança, a senha do e-mail (`EmailSettings:Password`) **não é armazenada diretamente no arquivo**, e sim lida a partir de uma variável de ambiente.

---

## 📌 Variável de Ambiente Necessária

- `EMAIL_PASSWORD`: Senha do e-mail que será utilizada para envio.

---

## ✅ Como Configurar

### No Windows (PowerShell)

#### 🔄 Variável Temporária (para a sessão atual)

```powershell
$env:EMAIL_PASSWORD = "sua_senha_aqui"
dotnet run
```

> ✅ **Não precisa de permissões de administrador.** Essa variável vale apenas durante a execução atual do terminal.

#### 💾 Variável Permanente para o Usuário

```powershell
[System.Environment]::SetEnvironmentVariable("EMAIL_PASSWORD", "sua_senha_aqui", "User")
```

> 🔒 **Sem necessidade de admin.** A variável ficará disponível em futuras sessões para o usuário atual.

#### 🛑 Variável Permanente para Todos os Usuários

```powershell
[System.Environment]::SetEnvironmentVariable("EMAIL_PASSWORD", "sua_senha_aqui", "Machine")
```

> ⚠️ **Requer execução como administrador.**

---

### No Linux / macOS (bash/zsh)

#### 🔄 Variável Temporária

```bash
export EMAIL_PASSWORD="sua_senha_aqui"
dotnet run
```

#### 💾 Variável Permanente (adicionar ao `.bashrc`, `.zshrc` ou similar)

```bash
echo 'export EMAIL_PASSWORD="sua_senha_aqui"' >> ~/.bashrc
source ~/.bashrc
```

---

## 💡 Dica

Você pode usar ferramentas como [dotenv](https://www.nuget.org/packages/DotNetEnv) para facilitar a leitura automática das variáveis a partir de um `.env` durante o desenvolvimento.

---

## 🛑 Importante

**Nunca** comite senhas ou arquivos `.env` com dados sensíveis no repositório. Utilize um `.gitignore` para isso:

```gitignore
.env
```

---

Feito isso, o projeto vai ler a senha diretamente da variável de ambiente, mantendo os dados sensíveis seguros.
