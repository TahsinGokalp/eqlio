---
title: Distinguir as ligações no texto por mais do que a cor
criteria: 1.4.1
---

## O que significa

Uma ligação está dentro de um parágrafo ou de outro bloco de texto, e a única coisa que a distingue das palavras à sua volta é a cor. Não tem sublinhado, negrito, contorno nem outra pista visual. As pessoas que não distinguem as duas cores veem uma frase normal e não têm forma de saber que parte dela é clicável.

A cor por si só só pode funcionar se a relação de contraste entre a cor da ligação e a cor do texto for de pelo menos 3:1 e se a ligação receber então uma pista que não seja a cor, como um sublinhado, quando o ponteiro passa por cima ou quando recebe o foco. A maioria das cores de ligação escolhidas para serem discretas não atinge esse contraste.

A verificação compara as cores e procura as pistas visuais habituais. Nem sempre consegue ver todas as técnicas de estilo, como imagens de fundo ou pseudoelementos, pelo que uma pessoa pode ter de confirmar se uma ligação assinalada é realmente difícil de identificar.

## Quem é afetado

- As pessoas com deficiências na visão das cores, que podem não ver a diferença de tonalidade.
- As pessoas com baixa visão, ou qualquer pessoa que leia num ecrã escuro ou com reflexos.
- Os utilizadores mais velhos, cuja perceção do contraste está muitas vezes reduzida.
- As pessoas com incapacidades cognitivas, que beneficiam de estilos de ligação claros e familiares.

## Como corrigir

1. Sublinhe as ligações que aparecem no meio do texto. É a pista mais simples e mais amplamente compreendida.
2. Se o design tiver de evitar sublinhados, utilize outra diferença visível que não dependa da cor, como o negrito com um contraste de 3:1 em relação ao texto, mais um sublinhado ou um contorno quando o ponteiro passa por cima e com o foco.
3. Não remova o sublinhado com `text-decoration: none` sem colocar outra pista no seu lugar.
4. Verifique também as cores das ligações visitadas; precisam do mesmo tratamento.
5. As ligações isoladas, como os menus de navegação ou os botões, não estão abrangidas por esta regra, já que a sua posição mostra que são interativas.

## Exemplos

```css incorrect
p a {
  color: #1a5fb4;
  text-decoration: none;
}
```

```css correct
p a {
  color: #1a5fb4;
  text-decoration: underline;
}
```
