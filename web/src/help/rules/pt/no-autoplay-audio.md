---
title: Não reproduzir som automaticamente sem forma de o parar
criteria: 1.4.2
---

## O que significa

Um elemento `<video>` ou `<audio>` tem o atributo `autoplay` e reproduz som durante mais de três segundos quando a página abre, e o elemento não tem nenhum controlo para o colocar em pausa ou baixar o volume.

O som que começa sozinho compete com tudo o resto que o utilizador está a ouvir. Para os utilizadores de leitores de ecrã, pode abafar a fala de que dependem para encontrar precisamente o controlo que o pararia.

## Quem é afetado

- Os utilizadores de leitores de ecrã, cuja saída de voz é encoberta pelo som da página.
- As pessoas com incapacidades cognitivas ou de atenção, que se distraem facilmente com sons inesperados.
- As pessoas com aparelhos auditivos ou sensibilidade ao ruído.
- Qualquer pessoa num local silencioso, no trabalho ou num espaço público.

## Como corrigir

1. Remova `autoplay` e deixe o utilizador iniciar a reprodução.
2. Se o conteúdo multimédia tiver de começar sozinho, adicione o atributo `muted` para que seja reproduzido sem som até o utilizador o ativar.
3. Adicione o atributo `controls`, ou os seus próprios botões de pausa e de volume com etiquetas claras, colocados antes do conteúdo multimédia, para que sejam fáceis de encontrar.
4. Se o som for curto, mantenha-o abaixo de três segundos e não o repita em ciclo.
5. Certifique-se de que o controlo para apenas o som da página, não o volume de todo o dispositivo.

A verificação olha para os atributos do elemento e, quando possível, para a duração do conteúdo multimédia. Nem sempre consegue saber a duração antecipadamente, nem se um controlo personalizado noutro ponto da página para o som, pelo que pode pedir uma confirmação manual.

## Exemplos

```html incorrect
<video src="/media/intro.mp4" autoplay></video>
```

```html correct
<video src="/media/intro.mp4" autoplay muted controls></video>
```

```html incorrect
<audio src="/media/ambient.mp3" autoplay loop></audio>
```

```html correct
<audio src="/media/ambient.mp3" controls></audio>
```
