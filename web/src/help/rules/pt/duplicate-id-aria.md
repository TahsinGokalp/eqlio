---
title: Usar valores id únicos nos elementos referidos por etiquetas e por ARIA
criteria: 4.1.2
---

## O que significa

Dois ou mais elementos da página partilham o mesmo `id`, e esse `id` é usado por um `<label for>` ou por um atributo ARIA como `aria-labelledby`, `aria-describedby` ou `aria-controls`. Um `id` deve identificar exatamente um elemento. Quando isso não acontece, o navegador escolhe apenas um deles, normalmente o primeiro, e a referência pode cair no elemento errado.

O resultado é um campo de formulário com a etiqueta errada, um botão descrito por uma mensagem sem relação com ele, ou um controlo que aponta para o painel errado. Nada parece errado no ecrã, mas a tecnologia de apoio diz aos utilizadores algo diferente do que eles veem.

A verificação automática encontra os valores `id` repetidos que são referidos. Não consegue dizer qual dos elementos devia ser o destino; isso tem de ser decidido a partir do conteúdo.

## A quem afeta

- Utilizadores de leitores de ecrã, que podem ouvir uma etiqueta ou descrição que pertence a outro campo.
- Utilizadores de controlo por voz, que podem dizer a etiqueta visível e descobrir que o nome que o navegador atribui ao campo é diferente.
- Pessoas que clicam numa etiqueta para colocar o foco num campo ou alterná-lo, quando o clique vai para outro campo.

## Como corrigir

1. Procure na página cada `id` assinalado e encontre todos os elementos que o usam.
2. Dê a cada elemento o seu próprio `id` e atualize os valores `for`, `aria-labelledby`, `aria-describedby` ou `aria-controls` que apontam para ele.
3. Quando o mesmo componente aparece mais do que uma vez, gere os valores `id` no código (por exemplo com um contador ou uma função da framework) em vez de os escrever à mão.
4. Verifique que as cópias ocultas, como uma versão móvel e uma versão de computador do mesmo formulário, não reutilizam valores `id`.
5. Teste os campos corrigidos com um leitor de ecrã para confirmar que cada um anuncia a etiqueta certa.

## Exemplos

```html incorrect
<label for="qty">Quantidade de canecas</label>
<input id="qty" type="number">
<label for="qty">Quantidade de pratos</label>
<input id="qty" type="number">
```

```html correct
<label for="qty-mugs">Quantidade de canecas</label>
<input id="qty-mugs" type="number">
<label for="qty-plates">Quantidade de pratos</label>
<input id="qty-plates" type="number">
```
