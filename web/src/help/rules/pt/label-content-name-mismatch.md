---
title: Incluir a etiqueta visível no nome acessível do controlo
criteria: 2.5.3
---

## O que significa

Uma ligação, um botão ou outro controlo mostra texto no ecrã, mas o seu nome acessível não contém esse texto. Isto acontece normalmente quando um `aria-label` ou `aria-labelledby` substitui as palavras visíveis por algo diferente. Por exemplo, um botão mostra "Enviar" no ecrã, mas tem `aria-label="Submeter formulário"`.

Os utilizadores de reconhecimento de voz ativam os controlos dizendo o que veem: "clicar em Enviar". Se "Enviar" não fizer parte do nome, o comando falha ou o programa tem de recorrer a métodos mais lentos, como sobreposições numeradas. Os utilizadores de leitores de ecrã que conseguem ver o ecrã também ficam confusos quando ouvem algo diferente do que é mostrado.

A verificação compara o texto visível com o nome acessível e assinala os casos em que o texto visível não está no nome. Nem sempre consegue lidar com ícones, abreviaturas ou símbolos que se pronunciam de forma diferente, pelo que os casos limite precisam do juízo de uma pessoa.

## Quem é afetado

- As pessoas que controlam o computador por voz, muitas vezes devido a incapacidades motoras ou a lesões por esforço repetitivo.
- Os utilizadores de leitores de ecrã com alguma visão, que ouvem uma etiqueta e veem outra.
- As pessoas com incapacidades cognitivas, para quem etiquetas que não coincidem aumentam a confusão.

## Como corrigir

1. Faça com que o nome acessível comece pelo texto visível, palavra por palavra. "Enviar" pode passar a "Enviar mensagem", mas não a "Submeter".
2. Se for necessário contexto adicional, acrescente-o depois das palavras visíveis, ou coloque-o em texto visualmente oculto ao lado delas, em vez de substituir o nome inteiro.
3. Remova `aria-label` quando o texto visível, por si só, já for um bom nome; o elemento passa então a ter o nome do seu conteúdo.
4. Mantenha a mesma ordem das palavras e a mesma ortografia. A pontuação e as maiúsculas não importam muito, mas mudar as palavras importa.
5. Trate à parte o texto que é apenas um ícone ou um símbolo; a regra aplica-se sobretudo a palavras reais mostradas no ecrã.

## Exemplos

```html incorrect
<button aria-label="Submeter formulário">Enviar</button>
<a href="/news" aria-label="Últimas atualizações">Ler mais notícias</a>
```

```html correct
<button>Enviar</button>
<a href="/news" aria-label="Ler mais notícias sobre lançamentos de produtos">Ler mais notícias</a>
```
