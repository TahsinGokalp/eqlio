---
title: Tornar os alvos de clique e de toque suficientemente grandes ou bem espaçados
criteria: 2.5.8
---

## O que significa

Uma ligação, um botão ou outro controlo tem menos de 24 por 24 píxeis CSS e está tão perto de outro controlo que não há espaço suficiente à sua volta. Os alvos pequenos e juntos são fáceis de falhar, e um deslize do dedo ou do ponteiro ativa o errado.

Um alvo pequeno é aceitável se tiver espaço suficiente: imagine um círculo com 24 píxeis de diâmetro centrado nele; esse círculo não pode tocar noutro alvo nem no círculo de outro alvo pequeno. Também há exceções, por exemplo ligações dentro de uma frase de texto, controlos cujo tamanho é definido pelo navegador e não pela página, e casos em que outro controlo da página faz o mesmo com um tamanho suficiente.

## Quem é afetado

- As pessoas com tremores, destreza limitada ou outras incapacidades motoras.
- As pessoas que utilizam ecrãs táteis, sobretudo com dedos maiores ou em movimento.
- As pessoas com baixa visão que ampliam o ecrã e utilizam um ponteiro com menos precisão.
- As pessoas mais velhas e qualquer pessoa que utilize um dispositivo com um ponteiro menos preciso.

## Como corrigir

1. Dê ao controlo um tamanho de pelo menos 24 por 24 píxeis CSS, com `min-width`, `min-height` ou preenchimento (padding); nas ações principais, procure um tamanho maior.
2. Se for necessário um ícone visual pequeno, mantenha o ícone pequeno mas aumente a área clicável à sua volta com preenchimento.
3. Caso contrário, deixe espaço suficiente entre os alvos vizinhos para que os seus círculos de 24 píxeis não se sobreponham.
4. Verifique se se aplica uma exceção, como uma ligação no meio do texto; nesse caso, o alvo pode ficar como está.

A verificação mede o tamanho e o espaçamento dos alvos tal como são desenhados. Nem sempre consegue avaliar as exceções, e os alvos que se sobrepõem a outro conteúdo podem precisar de uma observação manual.

## Exemplos

```html incorrect
<button type="button" aria-label="Anterior" style="width: 16px; height: 16px; padding: 0">‹</button>
<button type="button" aria-label="Seguinte" style="width: 16px; height: 16px; padding: 0">›</button>
```

```html correct
<button type="button" aria-label="Anterior" style="min-width: 24px; min-height: 24px">‹</button>
<button type="button" aria-label="Seguinte" style="min-width: 24px; min-height: 24px">›</button>
```
