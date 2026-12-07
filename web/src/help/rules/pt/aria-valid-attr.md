---
title: Usar apenas nomes de atributos ARIA reais
criteria: 4.1.2
---

## O que significa

Um elemento tem um atributo que começa por `aria-` mas que não está definido na especificação ARIA. Os navegadores só transmitem os atributos que conhecem, pelo que um atributo mal escrito ou inventado é ignorado sem aviso. O estado ou a relação que devia descrever nunca chega à tecnologia de apoio.

A maioria dos casos são erros de escrita (`aria-lable`, `aria-labeledby` com um só "l"), nomes inventados copiados entre projetos, ou atributos de uma versão de rascunho antiga da especificação. Por vezes uma biblioteca de componentes usa o prefixo `aria-` para as suas próprias definições, com o mesmo efeito.

A verificação automática compara o nome de cada atributo `aria-` com a lista da especificação. Não consegue saber o que se pretendia escrever, por isso é preciso decidir que atributo real, se algum, o deve substituir.

## A quem afeta

- Utilizadores de leitores de ecrã, que perdem o nome, o estado ou a descrição que o atributo devia fornecer.
- Utilizadores de controlo por voz, quando o atributo quebrado devia dar nome a um controlo.
- Programadores que mantêm a página, que podem julgar o elemento acessível por ter um atributo ARIA.

## Como corrigir

1. Analise cada atributo assinalado e encontre o nome correto. As correções habituais são `aria-label`, `aria-labelledby` (com dois "l"), `aria-describedby` e `aria-expanded`.
2. Se o atributo não se destinar de todo à tecnologia de apoio, mude-o para um atributo `data-`, por exemplo `data-tooltip-position`.
3. Se nenhum atributo real servir para o que precisa, procure um elemento HTML nativo ou outra função ARIA em vez de inventar um.
4. Depois de mudar o nome, verifique se o valor é válido para o atributo corrigido e se o atributo é permitido na função do elemento.
5. Esteja atento ao problema em modelos e componentes partilhados, onde um único erro de escrita se pode repetir em muitas páginas.

## Exemplos

```html incorrect
<input type="search" aria-lable="Pesquisar produtos">
<button aria-labeledby="close-label">X</button>
<span id="close-label" hidden>Fechar caixa de diálogo</span>
```

```html correct
<input type="search" aria-label="Pesquisar produtos">
<button aria-labelledby="close-label">X</button>
<span id="close-label" hidden>Fechar caixa de diálogo</span>
```
