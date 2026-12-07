---
title: Dar um nome a cada medidor
criteria: 1.1.1
---

## O que significa

Um elemento com `role="meter"` não tem nome acessível. Um medidor mostra uma medida dentro de um intervalo conhecido, como a utilização do disco, o nível da bateria ou a força de uma palavra-passe. Visualmente, a barra e a sua cor dizem tudo, mas a tecnologia de apoio só consegue comunicar o número; sem nome, um leitor de ecrã diz algo como "medidor, 70 por cento" sem qualquer indicação do que está a ser medido.

Quando uma página tem mais do que um medidor, o problema agrava-se: o utilizador ouve vários números e não os consegue distinguir.

A verificação encontra medidores sem qualquer nome. Não consegue avaliar se o nome acrescentado explica bem a medida, nem se o próprio valor é comunicado de forma útil.

## A quem afeta

- Utilizadores de leitores de ecrã, que ouvem um valor sem saber a que se refere.
- Utilizadores de linhas braille, que recebem o mesmo número sem contexto.
- Pessoas com deficiências cognitivas que usam ferramentas de leitura para compreender os gráficos no ecrã.

## Como corrigir

1. Se o medidor tiver uma etiqueta visível, dê um `id` à etiqueta e aponte para ela com `aria-labelledby` no medidor.
2. Se não houver etiqueta visível, acrescente um `aria-label` que dê nome à medida, como "Armazenamento utilizado".
3. Considere usar antes o elemento nativo `<meter>`, com uma etiqueta `<label for>`.
4. Se o número por si só não for significativo, acrescente `aria-valuetext` com uma versão legível, por exemplo "7 de 10 GB".
5. Não use um medidor para o progresso de uma tarefa; para isso existe `progressbar`.

## Exemplos

```html incorrect
<div role="meter" aria-valuenow="70" aria-valuemin="0" aria-valuemax="100">
  <div class="fill" style="width: 70%"></div>
</div>
```

```html correct
<span id="storage-label">Armazenamento utilizado</span>
<div role="meter" aria-valuenow="70" aria-valuemin="0" aria-valuemax="100"
     aria-labelledby="storage-label" aria-valuetext="7 de 10 GB">
  <div class="fill" style="width: 70%"></div>
</div>
```
