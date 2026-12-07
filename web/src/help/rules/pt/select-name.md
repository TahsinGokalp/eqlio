---
title: Dar uma etiqueta a cada lista pendente
criteria: 4.1.2
---

## O que significa

Um elemento `<select>` não tem nome acessível. Nenhum `<label>` está associado a ele, e não tem `aria-label` nem `aria-labelledby`. Um leitor de ecrã anuncia uma caixa de combinação e a opção selecionada, mas não para que serve a escolha.

Um utilizador que vê pode adivinhar a finalidade pelo texto próximo ou pela primeira opção, como "Escolher…". As tecnologias de apoio não fazem essa associação, e a primeira opção deixa de se ver assim que outra é selecionada.

## Quem é afetado

- Os utilizadores de leitores de ecrã, que ouvem uma lista sem explicação do que serve.
- Os utilizadores de controlo por voz, que precisam de uma etiqueta visível para dizer e selecionar o campo.
- As pessoas com incapacidades cognitivas, que beneficiam de uma etiqueta clara e permanente.
- Os utilizadores de rato e de ecrã tátil, que podem clicar num `<label>` correto para dar o foco ao campo.

## Como corrigir

1. Adicione um `<label>` visível com um atributo `for` igual ao `id` do `<select>`, ou coloque o `<select>` dentro do `<label>`.
2. Se o design tiver um texto visível que funcione como etiqueta, como o cabeçalho de uma coluna de tabela, aponte `aria-labelledby` para ele.
3. Utilize `aria-label` apenas quando não houver mesmo espaço para texto visível, e torne a finalidade clara pelo contexto.
4. Não dependa de uma opção de marcação de posição, como "Selecionar…", nem de `title` como única etiqueta.
5. Mantenha o texto da etiqueta curto e igual ao que as pessoas veem, para que os utilizadores de controlo por voz o possam dizer.

A verificação consegue saber se existe um nome. Não consegue saber se o nome é claro; uma pessoa tem de o avaliar.

## Exemplos

```html incorrect
<p>País</p>
<select id="country">
  <option value="">Escolher…</option>
  <option value="de">Alemanha</option>
</select>
```

```html correct
<label for="country">País</label>
<select id="country">
  <option value="">Escolher…</option>
  <option value="de">Alemanha</option>
</select>
```
