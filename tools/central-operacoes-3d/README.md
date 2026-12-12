# Gold Engine — Central de Operações 3D

Edifício virtual dos robôs do Gold Engine, inspirado no sistema de andares:
Laboratório → Demo principal → Observação → Real, com Terraço e Central de dados.
Só sobe de andar quem passa nos testes. O andar Real começa vazio.

## Como abrir

Abre `index.html` no browser. Precisa de internet para carregar o Three.js do CDN.
Arrasta para rodar, scroll para zoom, clica no robô dourado para ver a ficha.

## Estado atual

- Gold Engine no andar Demo principal: XAUUSD, Fimathe PCM, MT5, magic 7310001.
- Resultado do dia e drawdown ainda não são mostrados: só aparecem quando vierem
  de dados reais do MT5, nunca inventados.

## Próxima ligação

Alimentar o edifício com a saída do comando `status` da ferramenta
`GoldEngine.Tools.DemoTrade` (C# + worker Python), por exemplo através de um
`status.json` gerado localmente com: símbolo, magic, conta demo confirmada,
posições abertas filtradas pelo magic, resultado do dia e drawdown.

Segurança: conta demo nesta fase, nunca senhas no browser nem no repositório,
e o edifício é só visualização — não envia ordens.
