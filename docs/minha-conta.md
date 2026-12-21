# Minha conta

Clientes e barbeiros podem editar o próprio nome e telefone. Para alterar a senha,
informe a senha atual e escolha outra com pelo menos 12 caracteres. Para alterar
o e-mail, a senha atual é exigida e a troca só é concluída ao confirmar o link no
novo endereço.

Na tela de login, **Esqueci minha senha** solicita um link para o e-mail cadastrado.
O link expira em 30 minutos e só funciona uma vez. Alterar ou redefinir senha e
confirmar a troca de e-mail encerram as sessões antigas. Nenhuma alteração na
conta transfere reservas nem muda as permissões do barbeiro.

## Configuração de entrega

A API usa Resend por HTTPS, sem SMTP. Configure no Render, sem incluir segredos
no código, no front-end ou no chat:

- `ContaEmail__ResendApiKey`: chave de envio para o domínio autorizado.
- `ContaEmail__From`: remetente de um domínio verificado no provedor.
- `ContaEmail__FrontOrigin`: origem do Firebase, `https://maique-barber.web.app`.
- `ContaEmail__Enabled`: habilite apenas após configurar os itens anteriores.

Sem o provedor configurado, as operações por e-mail retornam indisponibilidade.
A alteração de nome, telefone e senha para quem está logado não depende do provedor.
Os testes usam uma caixa de mensagens fictícia, não contas de produção. Antes de
publicar, faça backup e confirme a entrega a uma caixa controlada em homologação.
A publicação da API deve anteceder a do Angular. Após uma mudança de credenciais,
não volte a um binário que não valida a versão da sessão. Qualquer procedimento
emergencial de retorno precisa invalidar os tokens anteriores e preservar os dados
da conta.
