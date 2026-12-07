---
title: Dar a cada frame um título que o distinga dos outros
criteria: 4.1.2
---

## O que significa

Dois ou mais elementos `<iframe>` ou `<frame>` da página partilham o mesmo nome acessível, normalmente o mesmo atributo `title`. Os leitores de ecrã conseguem listar todos os frames de uma página e permitir que as pessoas saltem diretamente para um deles. Quando várias entradas dessa lista dizem o mesmo, por exemplo "Conteúdo incorporado" três vezes, a pessoa tem de entrar em cada um para saber o que contém.

O nome de um frame funciona como a placa numa porta. Só ajuda se as placas de portas diferentes forem diferentes. A verificação compara os nomes e assinala os duplicados exatos. Não consegue dizer se dois nomes diferentes continuam demasiado vagos para se distinguirem, como "Vídeo" e "Leitor de vídeo"; isso exige o juízo de uma pessoa.

Se dois frames carregarem de facto o mesmo conteúdo, dar-lhes o mesmo nome pode estar correto. Nesse caso, pondere se os dois frames precisam mesmo de estar na página.

## A quem afeta

- Utilizadores de leitores de ecrã que percorrem uma lista de frames ou passam de frame em frame.
- Utilizadores de controlo por voz, que podem dizer o nome de um frame para mover o foco para ele.
- Pessoas com deficiências cognitivas, que beneficiam de etiquetas claras e distintas para cada região de uma página.

## Como corrigir

1. Encontre os frames que partilham um nome e descubra o que cada um contém realmente.
2. Reescreva cada `title` para que descreva esse frame em particular: "Mapa do nosso escritório de Lisboa" e "Mapa do nosso escritório do Porto" em vez de "Mapa" duas vezes.
3. Mantenha os títulos curtos e coloque primeiro a palavra que os distingue, para que as pessoas ouçam a diferença rapidamente.
4. Se os frames forem gerados a partir de um modelo, passe ao modelo o assunto específico em vez de um texto fixo.
5. Se existir também um `aria-label` ou `aria-labelledby`, lembre-se de que prevalece sobre `title`; torne também esse nome único.

## Exemplos

```html incorrect
<iframe src="https://video.example/v/123" title="Vídeo"></iframe>
<iframe src="https://video.example/v/456" title="Vídeo"></iframe>
```

```html correct
<iframe src="https://video.example/v/123" title="Vídeo: configurar a sua conta"></iframe>
<iframe src="https://video.example/v/456" title="Vídeo: convidar a sua equipa"></iframe>
```
