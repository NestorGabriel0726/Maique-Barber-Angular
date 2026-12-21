# Equipe de barbeiros

1. No painel, Maique abre **Equipe**, informa o nome e o e-mail do profissional e gera um convite.
2. Maique compartilha o link em particular. O convite pode ser usado uma vez e expira em 24 horas. Gerar outro link invalida o anterior.
3. O profissional abre o convite, define sua senha e entra com o e-mail do convite. Pode configurar o expediente e as folgas, consultar os próprios agendamentos e concluir ou cancelar os próprios atendimentos.
4. Maique escolhe **Liberar reservas** para colocar aquele profissional no seletor do cliente. Podem aparecer Maique e até dois profissionais adicionais. **Pausar reservas** só interrompe novas marcações; preserva atendimentos já marcados e permite gerenciá-los no painel do profissional.

O catálogo de serviços e preços continua compartilhado; só o titular pode editá-lo. A página inicial continua exibindo o expediente do titular. Reservas, expedientes e folgas anteriores não são reatribuídos.

## Publicação

- Validar em PostgreSQL descartável com as migrations anteriores, incluindo pelo menos uma reserva preexistente, e em tela de celular.
- Antes da migração na operação, fazer backup e testar a restauração. Publicar a API primeiro (a API continua aceitando o front antigo, que agenda para o titular) e depois o Angular, com a reescrita de rotas do Firebase.
- Depois de criar perfis de equipe, não voltar à API anterior: ela não conhece o isolamento por profissional. A reversão de banco exige um plano explícito para preservar os dados da equipe.
- Não há envio automático de e-mail ou mensagem ao profissional.
