---
title: Acessibilidade para programadores
summary: HTML semântico, utilização com o teclado, quando não utilizar ARIA, formulários e gestão do foco.
---

A maioria das barreiras é introduzida no código, e a maioria delas pode ser evitada no código. O navegador já dá aos elementos nativos uma função, um nome, um comportamento de teclado e o foco; o trabalho consiste sobretudo em não lhes retirar isso. Este guia aborda os hábitos que evitam os problemas que o Eqlio encontra com mais frequência. Cada secção tem ligações para as regras que a verificam e para os critérios de sucesso em que se baseiam.

## Começar pelo elemento que já faz o trabalho

Um `<button>` pode ser alcançado com a tecla Tab, ativado com Enter e Espaço, e é anunciado como botão. Um `<div>` com um tratamento de cliques não faz nada disso até ser reconstruído à mão, e a versão reconstruída fica normalmente incompleta. Utilize `<a href>` para ir para algum lado e `<button>` para fazer alguma coisa. Marque as listas como listas, os cabeçalhos como cabeçalhos, e as regiões da página com `<header>`, `<nav>`, `<main>` e `<footer>`.

- Dê a cada botão e a cada ligação um nome no seu texto, ou em `aria-label` quando mostra apenas um ícone.
- Não coloque um elemento interativo dentro de outro, como um botão dentro de uma ligação.
- Mantenha `<li>` dentro de `<ul>` ou `<ol>`, e `<dt>` e `<dd>` dentro de `<dl>`.

```html incorrect
<div class="btn" onclick="save()">Guardar</div>
<a href="/cart"><button>Carrinho</button></a>
```

```html correct
<button type="button" onclick="save()">Guardar</button>
<a href="/cart">Carrinho</a>
```

```related
rules: button-name, link-name, nested-interactive, list
criteria: 1.3.1, 4.1.2
```

## Fazer com que tudo funcione com o teclado

Tudo o que um rato consegue fazer, o teclado também tem de conseguir, numa ordem sensata e sem ficar preso. Os controlos nativos fazem-no sem esforço. Os widgets personalizados precisam de `tabindex="0"` para serem alcançados, de tratamento das teclas Enter, Espaço e das setas quando o padrão o prevê, e de uma forma de sair com Escape ou Tab.

- Não utilize um `tabindex` positivo; quebra a ordem da página.
- Uma área deslocável sem conteúdo focável no seu interior precisa de `tabindex="0"` para que o teclado a possa deslocar.
- Teste por si próprio: afaste o rato e percorra a página com Tab, Shift+Tab, Enter, Espaço e Escape.

```html incorrect
<span class="menu-toggle" onclick="openMenu()">Menu</span>
<div class="log" style="overflow: auto; height: 10rem">…</div>
```

```html correct
<button type="button" aria-expanded="false" aria-controls="menu">Menu</button>
<div class="log" style="overflow: auto; height: 10rem" tabindex="0" role="region" aria-label="Registo de atividade">…</div>
```

```related
rules: keyboard-unreachable, keyboard-trap, scrollable-region-focusable
criteria: 2.1.1, 2.1.2, 2.4.3
```

## Utilizar ARIA apenas onde o HTML não chega

O ARIA altera o que as tecnologias de apoio anunciam; não acrescenta comportamento. Uma função ou um estado errado é pior do que nenhum, porque promete algo que o elemento não faz. A primeira regra do ARIA é não o utilizar quando existe um elemento ou um atributo nativo.

- Não acrescente uma função que o elemento já tem, como `role="button"` num `<button>`.
- Utilize apenas funções, atributos e valores que existem, e apenas em elementos que os permitem.
- Nunca oculte um elemento focável com `aria-hidden="true"`; os utilizadores de teclado continuam a chegar a ele, mas os leitores de ecrã não dizem nada.
- Quando utilizar uma função, acrescente tudo o que ela exige, como `aria-checked` em `role="checkbox"`, e mantenha os estados atualizados no script.

```html incorrect
<div role="checkbox" onclick="toggle(this)">Enviem-me novidades</div>
<a href="/help" aria-hidden="true">Ajuda</a>
```

```html correct
<label><input type="checkbox" name="updates"> Enviem-me novidades</label>
<a href="/help">Ajuda</a>
```

```related
rules: aria-roles, aria-allowed-attr, aria-required-attr, aria-hidden-focus
criteria: 1.3.1, 4.1.2
```

## Dar uma etiqueta a cada campo de formulário

Um campo precisa de uma etiqueta visível associada a ele no código, para que os leitores de ecrã a anunciem e um clique na etiqueta mova o foco para o campo. Um texto de marcação de posição (placeholder) não é uma etiqueta: desaparece assim que alguém escreve. Agrupe os botões de opção e as caixas de verificação relacionados num `<fieldset>` com um `<legend>`.

- Associe a etiqueta com `<label for>` ou envolvendo o campo.
- Coloque as indicações e as mensagens de erro junto ao campo e associe-as com `aria-describedby`; defina `aria-invalid="true"` num campo com erro.
- Adicione `autocomplete` com um valor válido nos campos sobre o utilizador, como `email` ou `postal-code`.
- Diga em texto o que correu mal e como corrigir; um contorno vermelho, por si só, não basta.

```html incorrect
<input type="email" placeholder="Email">
<span class="error">Inválido</span>
```

```html correct
<label for="email">Email</label>
<input id="email" type="email" autocomplete="email" aria-describedby="email-error" aria-invalid="true">
<p id="email-error">Introduza um endereço de email como nome@exemplo.pt.</p>
```

```related
rules: label, select-name, autocomplete-valid
criteria: 1.3.1, 1.3.5, 3.3.2, 4.1.2
```

## Gerir o foco quando a página muda

Quando um script altera o que está no ecrã, o foco do teclado tem de ir para um sítio sensato. Caso contrário, os utilizadores de teclado e de leitores de ecrã ficam para trás em conteúdo que já não existe, ou recomeçam a partir do topo da página.

- Quando uma caixa de diálogo abre, mova o foco para dentro dela, mantenha-o lá enquanto estiver aberta e devolva-o ao controlo que a abriu quando fechar. O elemento nativo `<dialog>` com `showModal()` faz a maior parte disto.
- Depois de uma mudança de página do lado do cliente, mova o foco para o cabeçalho principal da nova página ou para `<main>`, e atualize o título do documento.
- Dê à página, como primeiro elemento focável, uma ligação para saltar para o conteúdo principal.
- Não deixe que cabeçalhos fixos, faixas ou botões de chat tapem o elemento com foco.

```html incorrect
<div class="modal" style="display: block">
  <div class="close" onclick="closeModal()">×</div>
  …
</div>
```

```html correct
<dialog id="confirm" aria-labelledby="confirm-title">
  <h2 id="confirm-title">Eliminar o projeto?</h2>
  <button type="button" onclick="this.closest('dialog').close()">Cancelar</button>
</dialog>
<script>document.getElementById('confirm').showModal()</script>
```

```related
rules: keyboard-focus-order, keyboard-focus-obscured, keyboard-skip-link, bypass
criteria: 2.4.1, 2.4.3, 2.4.11
```
