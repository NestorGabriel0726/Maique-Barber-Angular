# Prévia de telas (TCC) — branch `previa-telas-tcc`

Modo de demonstração **isolado** para abrir login, agendamento e dashboard no celular sem API/banco reais.

## Como abrir localmente

```bash
git checkout previa-telas-tcc
npm install
npm run start:demo
```

No celular (mesma rede Wi‑Fi do PC): acesse `http://<IP-do-PC>:4200/login`.

Build normal (`npm start` / `npm run build`) **não** ativa o modo demo (`demoMode: false`).

## Credenciais fictícias

| Perfil   | E-mail                         | Senha          | Tela          |
|----------|--------------------------------|----------------|---------------|
| Cliente  | `cliente.previa@demo.local`    | `DemoCliente1` | Agendamento   |
| Barbeiro | `barbeiro.previa@demo.local`   | `DemoBarbeiro1`| Dashboard     |

Use **Sair** para trocar de perfil. O login de cliente não abre o painel do barbeiro.

## Observações

- Alterações de status/reservas ficam só na sessão do navegador (localStorage demo).
- Esta branch não publica nem substitui o site atual (`gh-pages` / hospedagem).
- Link público navegável separado: ainda **não** há — falta um host estático dedicado à prévia (sem sobrescrever o site no ar).
