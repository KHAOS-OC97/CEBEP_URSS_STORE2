# Paridade do CEBEP PowerShell com o CEBEP WPF

Este documento usa como referência o arquivo histórico `CEBEP-URSS-Store.ps1` enviado para esta revisão. O objetivo é preservar os fluxos úteis do aplicativo antigo, modernizar a implementação em C#/WPF e manter os recursos que já existem somente no WPF.

## Mapa de funcionalidades

| Área do PowerShell | Situação no WPF atual | Trabalho de paridade |
|---|---|---|
| Início / dashboard | Parcial | Resumo de hardware existe; melhorar cartões, atualização sem travar e atalhos. |
| Runtimes / perfis por jogo | Implementado parcialmente | Manter catálogo, instalação com SHA-256, backups e perfis; revisar a cobertura do catálogo antigo e os estados instalados. |
| Essenciais | Parcial | Manter os links/componentes do Windows e o catálogo de ferramentas; revisar detecção, instalação e desinstalação. |
| Limpeza | Parcial | Os alvos de limpeza existem; trazer melhor estimativa, seleção, progresso, confirmação e feedback por item. |
| Faxina CEBEP | Parcial | Busca, categorias, switches, presets e undo já existem; comparar todos os itens do catálogo antigo e completar a cobertura. |
| Otimização | Parcial | Preservar Sistema, Rede, Energia e Disco/Reparo; conferir cada ajuste, reversibilidade e relatório de resultado. |
| Monitor | Parcial | Métricas, discos e ficha do PC existem; HUD flutuante foi acrescentado nesta branch. Faltam histórico/gráficos, alertas de temperatura configuráveis e amostragem mais rica. |
| Jogos | Parcial | Perfis e instalação por pasta existem; ainda falta a biblioteca detectada com capas, tempo de jogo e preferências por jogo do PowerShell. |
| Ferramentas | Parcial | Organizador de Downloads, modo jogo, WinSAT, drivers e restore point existem. Mapa de disco, duplicados/arquivos grandes ainda precisam de UI; listas de programas, startup e sobras precisam permitir agir sobre itens, não apenas mostrar contagens. |
| Temas e idiomas | Parcial | Temas e idiomas existem; trazer as opções visuais do PowerShell sem sacrificar consistência e contraste. |
| Toasts, bandeja e assistente | Ausente/parcial | Adicionar notificações consistentes, tray icon, wizard e preferências de comportamento. |
| Histórico / snapshots de hardware | Ausente | Adicionar histórico leve e comparador de snapshots, com retenção configurável. |
| RGB / OpenRGB | Ausente | Integração opcional com OpenRGB, detecção de dispositivos, perfis e zonas; não deve ser dependência obrigatória. |
| Conta / convites / administração | Não migrar nesta fase | O PowerShell usa Firebase e uma chave/API de backend antigo. Não copiar credenciais, endpoints ou regras de acesso sem redesenhar e auditar o backend. |
| Atualizador do aplicativo | Incompleto | O WPF contém interfaces/serviços de segurança, mas o fluxo de download/aplicação ainda está marcado como não implementado. Usar GitHub Releases do repositório atual, validar hash/assinatura e aplicar atualização com rollback. |
| Publicação | Configurada + contingência local | Tags `v*` disparam GitHub Actions. O script `publicar-release.ps1` compila e envia a Release via GitHub CLI quando o runner hospedado não inicia. |

## Paridade visual a preservar

A identidade visual de referência é dark, com fundo vinho/preto, superfícies em carvão, acento bordô, texto marfim e detalhes dourados. A hierarquia do PowerShell deve orientar o WPF: dashboard com cartões e gauges, navegação clara, páginas com cabeçalho e subtítulo, categorias filtráveis, barras de status/progresso, mensagens toast, janelas auxiliares e HUD compacto.

Não copiar o monólito PowerShell como código. Portar os comportamentos para serviços testáveis, ViewModels pequenos, controles WPF reutilizáveis e operações assíncronas reais.

## Prioridade de execução

1. **Fluidez:** nenhuma consulta WMI, enumeração grande de arquivos, leitura de registro ou espera de processo na UI thread; cache de dados e ViewModels; impedir timers sobrepostos; atualização de UI com Dispatcher assíncrona.
2. **Paridade funcional:** completar ferramentas e fluxos marcados como parciais; mostrar resultado e oferecer ações reais em listas de programas, startup, sobras, duplicados e arquivos grandes.
3. **Design:** consolidar componentes, cartões responsivos, cabeçalhos, estados selecionados, feedback, acessibilidade, escala e navegação.
4. **Recursos adicionais:** biblioteca de jogos, histórico/alertas, bandeja, assistente e RGB opcional.
5. **Atualizador e publicação:** validar fluxo de update assinado; manter a publicação por tag e o fallback local.

## Segurança e decisões de migração

- Não copiar a chave Firebase nem endpoints/account database do script legado. Conta, convites e painel administrativo precisam de backend próprio, regras revisadas e armazenamento de credenciais protegido.
- Ações que alteram Registro, pacotes AppX, energia, rede, drivers ou arquivos devem indicar impacto, pedir confirmação quando necessário, criar backup/restore point quando suportado e registrar o resultado.
- Localizar processos e arquivos de forma segura; não excluir candidatos de duplicidade/sobras automaticamente.
- O EXE de distribuição atual não possui assinatura Authenticode.
