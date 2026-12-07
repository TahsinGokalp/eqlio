---
title: Dar a cada frame um nome que descreva o seu conteúdo
criteria: 4.1.2
---

## O que significa

Um `<iframe>` ou `<frame>` não tem nome acessível. Não tem atributo `title`, ou o `title` está vazio, e também não existe `aria-label` nem `aria-labelledby`. Quando um leitor de ecrã chega ao frame, só consegue anunciar "frame" ou ler o endereço da página incorporada, o que raramente ajuda.

Os frames contêm muitas vezes conteúdo importante: vídeos, mapas, formulários de pagamento, janelas de conversação, publicidade. Um nome permite às pessoas decidir se entram no frame ou se o ignoram, e encontrá-lo de novo numa lista dos frames da página.

A verificação consegue dizer se existe um nome. Não consegue dizer se o nome tem significado; um `title` "iframe" ou "frame1" passa na verificação mas não ajuda ninguém, por isso uma pessoa deve ler os nomes.

## A quem afeta

- Utilizadores de leitores de ecrã, que ouvem o nome do frame quando chegam a ele ou quando listam os frames de uma página.
- Utilizadores de controlo por voz, que precisam de um nome para dizer quando querem ir para o frame.
- Pessoas que usam linhas braille, onde um frame sem nome aparece apenas como uma função.

## Como corrigir

1. Acrescente um atributo `title` a cada `<iframe>` e `<frame>`.
2. Descreva em poucas palavras o que o frame contém ou faz: "Mapa da localização da loja", "Formulário de pagamento com cartão", "Vídeo de demonstração do produto".
3. Evite palavras genéricas como "iframe", "incorporado" ou "conteúdo" por si só.
4. Se o frame for decorativo ou puramente técnico (por exemplo um frame de rastreio oculto), oculte-o para todos com `hidden` ou `display: none` e não lhe dê conteúdo focável, em vez de o deixar sem nome.
5. Se um cabeçalho visível já descrever o conteúdo incorporado, pode apontar para ele com `aria-labelledby` em vez de repetir o texto em `title`.
6. Torne o nome único se houver vários frames na página.

## Exemplos

```html incorrect
<iframe src="https://maps.example/embed?q=harbor+street+12"></iframe>
```

```html correct
<iframe src="https://maps.example/embed?q=harbor+street+12"
        title="Mapa com a localização da nossa loja na Harbor Street"></iframe>
```
