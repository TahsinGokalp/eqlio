---
title: Acessibilidade para editores de conteúdo
summary: Cabeçalhos, alternativas textuais, texto das ligações, tabelas, linguagem simples e publicação de documentos e vídeos.
---

Um modelo acessível pode, mesmo assim, ser preenchido com conteúdo que exclui pessoas: uma imagem sem alternativa textual, uma ligação "clique aqui", uma tabela feita com espaços, um vídeo sem legendas. Os editores tomam estas decisões todos os dias, normalmente no editor de um sistema de gestão de conteúdos e não no código. Este guia aborda o que verificar antes de publicar. Os exemplos mostram o HTML que o editor produz; na maioria dos editores, as mesmas escolhas são botões e campos. Cada secção tem ligações para as regras que a verificam e para os critérios de sucesso em que se baseiam.

## Estruturar a página com um título e cabeçalhos

Os utilizadores de leitores de ecrã saltam de cabeçalho em cabeçalho para se orientarem, tal como os leitores que veem percorrem a página com os olhos. Os cabeçalhos só ajudam quando são cabeçalhos verdadeiros, e não texto a negrito, e quando os seus níveis mostram a estrutura. O título da página, mostrado no separador do navegador, é a primeira coisa a ser anunciada.

- Dê a cada página um título único que comece pelo que é específico da página: "Horário – Biblioteca Municipal".
- Utilize um cabeçalho de primeiro nível para o tema da página e depois cabeçalhos de segundo nível para as suas secções, sem saltar níveis.
- Escolha o nível de um cabeçalho pelo seu lugar na estrutura, não pelo tamanho com que aparece.

```html incorrect
<title>Página</title>
<p><b>Horário</b></p>
<h4>Feriados</h4>
```

```html correct
<title>Horário – Biblioteca Municipal</title>
<h1>Horário</h1>
<h2>Feriados</h2>
```

```related
rules: document-title
criteria: 1.3.1, 2.4.2, 2.4.6
```

## Escrever alternativas textuais para as imagens

Uma alternativa textual substitui a imagem para as pessoas que não a conseguem ver. Escreva o que a imagem diz ao leitor naquele sítio, numa frase ou menos; a mesma fotografia pode precisar de um texto diferente em páginas diferentes. Uma imagem que apenas decora recebe uma alternativa vazia, para que os leitores de ecrã a ignorem.

- Não comece com "Imagem de"; os leitores de ecrã já dizem que se trata de uma imagem.
- Numa imagem que é uma ligação, diga para onde a ligação leva.
- Num gráfico ou numa infografia, dê uma alternativa curta e coloque a informação completa no texto ou numa tabela ao lado.
- Não coloque texto em imagens; se tiver mesmo de o fazer, repita-o todo na alternativa.

```html incorrect
<img src="team-2026.jpg" alt="IMG_4031.jpg">
<img src="sales-chart.png">
```

```html correct
<img src="team-2026.jpg" alt="Os doze membros da equipa de apoio em frente ao novo escritório">
<img src="sales-chart.png" alt="As vendas subiram em todos os trimestres de 2026; os valores estão na tabela abaixo.">
```

```related
rules: image-alt, role-img-alt, svg-img-alt
criteria: 1.1.1
```

## Fazer com que o texto das ligações diga para onde levam

Muitas pessoas percorrem as ligações de uma página como uma lista, sem o texto à sua volta. "Clique aqui", "Ler mais" e endereços sem mais nada soam todos iguais nessa lista. O texto da ligação, sozinho ou com a sua frase, tem de dizer para onde a ligação leva.

- Coloque dentro da ligação as palavras que dizem qual é o destino.
- Indique o formato e o tamanho de um ficheiro para descarregar: "Relatório anual (PDF, 2 MB)".
- Dê o mesmo texto às ligações para o mesmo destino, e textos diferentes às ligações para destinos diferentes.

```html incorrect
<p>O nosso relatório anual está pronto. <a href="/report.pdf">Clique aqui</a>.</p>
<a href="https://example.com/a/b?id=4031">https://example.com/a/b?id=4031</a>
```

```html correct
<p>Descarregue o <a href="/report.pdf">relatório anual de 2026 (PDF, 2 MB)</a>.</p>
<a href="https://example.com/a/b?id=4031">Formulário de pedido de cartão de leitor</a>
```

```related
rules: link-name
criteria: 2.4.4
```

## Utilizar tabelas para dados, com células de cabeçalho

Um leitor de ecrã lê uma tabela de dados célula a célula e anuncia o cabeçalho de cada coluna e de cada linha, desde que a tabela tenha células de cabeçalho verdadeiras. Utilize tabelas apenas para dados, nunca para colocar texto lado a lado, e mantenha-as simples.

- Marque a primeira linha, e a primeira coluna quando esta dá nome às linhas, como células de cabeçalho.
- Dê à tabela uma legenda da tabela, ou um cabeçalho imediatamente antes dela, que diga o que mostra.
- Evite células unidas e linhas vazias utilizadas como espaçamento; divida uma tabela complexa em várias tabelas simples.

```html incorrect
<table>
  <tr><td><b>Dia</b></td><td><b>Horário</b></td></tr>
  <tr><td>Segunda-feira</td><td>9:00–17:00</td></tr>
</table>
```

```html correct
<table>
  <caption>Horário</caption>
  <tr><th scope="col">Dia</th><th scope="col">Horário</th></tr>
  <tr><th scope="row">Segunda-feira</th><td>9:00–17:00</td></tr>
</table>
```

```related
rules: th-has-data-cells, td-headers-attr
criteria: 1.3.1
```

## Escrever de forma simples e marcar o idioma

Um texto claro ajuda toda a gente, e algumas pessoas mais do que a maioria: pessoas com incapacidades cognitivas ou de aprendizagem, pessoas que leem numa segunda língua, pessoas com pressa. Os leitores de ecrã também precisam de saber o idioma do texto para o pronunciar corretamente.

- Coloque primeiro a informação mais importante; utilize frases curtas e palavras do dia a dia.
- Explique as abreviaturas e os termos técnicos na primeira vez que os utilizar.
- Divida os textos longos com cabeçalhos e listas.
- Quando uma passagem estiver num idioma diferente do da página, marque o seu idioma; a maioria dos editores tem uma opção para isso.

```html incorrect
<p>Os requerimentos deverão ser submetidos subsequentemente à receção da documentação requerida por parte do BAC.</p>
<p>Il nostro motto: la biblioteca è di tutti.</p>
```

```html correct
<p>Envie o seu pedido depois de o Balcão de Atendimento ao Cliente lhe enviar os formulários.</p>
<p>O nosso lema: <span lang="it">la biblioteca è di tutti</span>.</p>
```

```related
rules: valid-lang, html-has-lang
criteria: 3.1.1, 3.1.2
```

## Publicar documentos e vídeos com cuidado

Um PDF ou um vídeo faz parte da página e precisa do mesmo cuidado. Um PDF digitalizado é apenas uma imagem de texto; um vídeo sem legendas exclui todas as pessoas que não o conseguem ouvir.

- Prefira uma página web a um documento. Quando publicar um PDF, exporte-o, como PDF etiquetado, a partir de uma origem com cabeçalhos, título, idioma e alternativas textuais.
- Dê a cada vídeo com fala legendas revistas, e não apenas criadas automaticamente, e uma transcrição para o áudio.
- Descreva no vídeo, ou numa audiodescrição, o que é mostrado e não é dito.
- Não deixe que o áudio ou o vídeo comecem a ser reproduzidos sozinhos com som.

```html incorrect
<video src="welcome.mp4" autoplay></video>
```

```html correct
<video src="welcome.mp4" controls>
  <track kind="captions" src="welcome.pt.vtt" srclang="pt" label="Português">
</video>
<p><a href="welcome-transcript.html">Transcrição do vídeo de boas-vindas</a></p>
```

```related
rules: video-caption, no-autoplay-audio
criteria: 1.2.2, 1.2.3, 1.2.5, 1.4.2
```
