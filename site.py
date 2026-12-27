"""Monta index.html, en/index.html e sitemap.xml. Para mudar um texto do site, mude aqui e rode: python site.py"""
import json, hashlib
B = 'https://mottacvh.github.io/barisland/'; G = 'https://github.com/Mottacvh/barisland'; Z = G + '/releases/latest/download/BarIsland.zip'
IC = {
 'painel': '<path d="M4 7h9M17 7h3M4 17h3M11 17h9"/><circle cx="15" cy="7" r="2"/><circle cx="9" cy="17" r="2"/>', 'ilha': '<rect x="3" y="8" width="18" height="8" rx="4"/>',
 'baixar': '<path d="M12 4v11M7 11l5 5 5-5M5 20h14"/>', 'duvida': '<circle cx="12" cy="12" r="9"/><path d="M9.500 9.500a2.500 2.500 0 113.600 2.300c-.8.400-1.100.9-1.100 1.700M12 16.800h.01"/>', 'codigo': '<path d="M8 7l-5 5 5 5M16 7l5 5-5 5"/>',
 'musica': '<path d="M9 18V5l11-2v13"/><circle cx="6" cy="18" r="3"/><circle cx="17" cy="16" r="3"/>', 'volume': '<path d="M4 9v6h4l5 4V5L8 9zM16.500 9a4 4 0 010 6M19 6.500a8 8 0 010 11"/>', 'carregador': '<path d="M13 2L5 14h6l-1 8 9-13h-6z"/>', 'timer': '<circle cx="12" cy="13" r="8"/><path d="M12 9v4l2.500 2M9 2h6"/>',
 'janelas': '<rect x="3" y="4" width="13" height="10" rx="2"/><path d="M8 18h11a2 2 0 002-2V9"/>', 'alfinete': '<path d="M9 3h6l-1 7 4 4H6l4-4zM12 14v7"/>', 'esconder': '<path d="M4 20h16M12 4v10M8 10l4 4 4-4"/>', 'nota': '<path d="M5 3h10l4 4v14H5zM9 11h6M9 15h6"/>', 'medidor': '<path d="M4 18a9 9 0 1116 0M12 15l4-5"/>', 'salvar': '<path d="M12 3l2.700 5.800 6.300.8-4.600 4.300 1.200 6.200L12 17l-5.600 3.100 1.200-6.200L3 9.600l6.300-.8z"/>',
}
svg = lambda n: f'<svg class="i" viewBox="0 0 24 24" aria-hidden="true">{IC[n]}</svg>'

PT = dict(lang='pt-BR', url=B, r='', outra='en/', outraL='en', outraT='English',
 t='BarIsland: personalizar a barra de tarefas do Windows 11',
 d='Programa grátis para personalizar a barra de tarefas do Windows 11: cor, transparência, cantos arredondados, efeitos, notch e ilha dinâmica.',
 h1='A barra do Windows&nbsp;11, do seu jeito', og='A barra do Windows 11, do seu jeito',
 lead='Mude a cor, a forma e o lugar da barra de tarefas e ganhe uma ilha dinâmica no topo da tela.', baixar='Baixar grátis', req='Windows 11 de 64 bits, 79 MB',
 dica='Este painel funciona. Mexa nele e veja a barra desta página mudar.', painelL='Painel do BarIsland para testar', menuL='Páginas do painel', semjs='Painel do BarIsland para personalizar a barra de tarefas',
 ilhaL='Abrir a ilha dinâmica', nada='Sua música aqui', art='Demonstração, sem som', pau='Pausar', toc='Tocar', av=['Música nova', 'Seu artista', 'Carregando', 'O timer acabou!'],
 nav=['Início', 'Painel', 'Ilha', 'Instalar', 'Perguntas', 'Código no GitHub'], navL='Navegação do site',
 it='Uma ilha que avisa e some', ip='A pílula no topo desta página é a ilha dinâmica. Ela cresce quando algo acontece e volta ao tamanho dela. No programa, passe o mouse para abrir música, relógio, notas e sistema.',
 ib=['Trocar a música', 'Mudar o volume', 'Ligar o carregador', 'Acabar o timer'], ialt='Ilha aberta no BarIsland, com relógio, cronômetro e timer',
 mt='E no dia a dia', mais=[('janelas', 'Miniaturas das janelas', 'Pare o mouse em cima de um programa aberto para ver as janelas dele.'), ('alfinete', 'Programas fixados', 'Arraste um programa ou arquivo para cima da barra e ele fica ali.'), ('esconder', 'Barra que se esconde', 'Ela some quando você não usa e volta ao encostar o mouse na borda.'), ('nota', 'Notas e lembretes', 'Anote na ilha e receba um aviso na hora marcada.'), ('medidor', 'Uso do computador', 'Processador, memória, bateria e disco em um lugar só.'), ('salvar', 'Seus estilos guardados', 'Salve o visual que você montou ou mande em um arquivo para um amigo.')],
 st='Instale em três passos', ps=[('Baixe e extraia o zip', 'Clique nele com o botão direito e escolha “Extrair tudo”. Deixe os arquivos juntos na pasta.'), ('Abra o BarIsland.exe', 'Não precisa instalar nada. O painel abre na hora.'), ('Ligue “Usar a barra nova”', 'Ligue também “Iniciar junto com o Windows”, logo abaixo, se quiser ela pronta sempre que ligar o computador.')],
 avt='Se aparecer “O Windows protegeu o computador”', avp='O aviso vem porque o programa não tem assinatura digital paga. Se você baixou por esta página, clique em “Mais informações” e depois em “Executar assim mesmo”. O código é aberto para quem quiser conferir.',
 ft='Perguntas comuns', fq=[('Dá para voltar à barra original?', 'Sim. Clique com o botão direito na barra e escolha “Voltar para a barra do Windows”. Para tirar o programa, vá em Geral e clique em “Desinstalar o BarIsland”.'), ('Ele envia meus dados?', 'Não. Notas e configurações ficam só no seu computador.'), ('Funciona no Windows 10?', 'Não. Ele foi feito para o Windows 11 de 64 bits.'), ('Como eu atualizo?', 'Feche o BarIsland, baixe o zip novo e troque a pasta. Suas configurações continuam salvas.'), ('Achei um defeito. Onde eu aviso?', 'Na página do projeto no GitHub, em “Issues”.')],
 fim='Gostou da sua barra? Leve para o Windows', ver='Ver o código', rod='BarIsland é um projeto independente, de código aberto (licença MIT), sem ligação com a Microsoft.')
EN = dict(PT, lang='en', url=B + 'en/', r='../', outra='../', outraL='pt-BR', outraT='Português',
 t='BarIsland: Windows 11 taskbar customizer with Dynamic Island',
 d='Free app to customize the Windows 11 taskbar: color, transparency, rounded corners, effects, a notch and a Dynamic Island.',
 h1='The Windows&nbsp;11 taskbar, your way', og='The Windows 11 taskbar, your way',
 lead='Change the color, shape and place of your taskbar and get a dynamic island at the top of the screen.', baixar='Download free', req='64-bit Windows 11, 79 MB. The app itself is in Brazilian Portuguese only, for now.',
 dica='This panel works. Play with it and watch the bar on this page change.', painelL='BarIsland panel to try', menuL='Panel pages', semjs='BarIsland settings to customize the taskbar',
 ilhaL='Open the dynamic island', nada='Your music here', art='Demo, no sound', pau='Pause', toc='Play', av=['New song', 'Your artist', 'Charging', 'Time is up!'],
 nav=['Home', 'Panel', 'Island', 'Install', 'Questions', 'Code on GitHub'], navL='Site navigation',
 it='An island that tells you and goes away', ip='The pill at the top of this page is the dynamic island. It grows when something happens, then goes back to its size. In the app, hover it to open music, clock, notes and system.',
 ib=['Change the song', 'Change the volume', 'Plug in the charger', 'Finish the timer'], ialt='Open island in BarIsland, with clock, stopwatch and timer',
 mt='And every day', mais=[('janelas', 'Window previews', 'Rest the mouse on an open app to see its windows.'), ('alfinete', 'Pinned apps', 'Drag an app or file onto the bar and it stays there.'), ('esconder', 'A bar that hides', 'It goes away when you are not using it and returns when the mouse touches the edge.'), ('nota', 'Notes and reminders', 'Write on the island and get an alert at the time you set.'), ('medidor', 'Computer usage', 'Processor, memory, battery and disk in one place.'), ('salvar', 'Your styles, saved', 'Save the look you built or send it to a friend as a file.')],
 st='Install in three steps', ps=[('Download and extract the zip', 'Right-click it and choose “Extract All”. Keep the files together in the folder.'), ('Open BarIsland.exe', 'There is nothing to install. The panel opens right away.'), ('Turn on “Usar a barra nova”', 'It means “use the new bar”. Right below it, “Iniciar junto com o Windows” has it ready every time Windows starts.')],
 avt='If you see “Windows protected your PC”', avp='The warning shows because the app has no paid digital signature. If you downloaded it from this page, click “More info” and then “Run anyway”. The code is open for anyone to check.',
 ft='Common questions', fq=[('Can I go back to the original taskbar?', 'Yes. Right-click the bar and choose “Voltar para a barra do Windows”. To remove the app, open Geral and click “Desinstalar o BarIsland”.'), ('Does it send my data?', 'No. Notes and settings stay on your computer.'), ('Does it work on Windows 10?', 'No. It was made for 64-bit Windows 11.'), ('How do I update?', 'Close BarIsland, download the new zip and replace the folder. Your settings are kept.'), ('I found a bug. Where do I report it?', 'On the GitHub project page, under “Issues”.')],
 fim='Like your bar? Take it to Windows', ver='See the code', rod='BarIsland is an independent open source project (MIT license), not affiliated with Microsoft.')

# O endereço muda junto com o conteúdo, para o navegador não misturar página nova com visual antigo guardado
def versao(arq):
    return arq + '?v=' + hashlib.sha256(open(arq, encoding='utf-8').read().encode()).hexdigest()[:8]

def morros():
    return '<svg class="morros" viewBox="0 0 1440 500" preserveAspectRatio="none" aria-hidden="true"><path class="m1" d="M-9 210C190 90 340 80 560 170s420 90 889-70v409H-9z"/><path class="m2" d="M-9 300c250-100 470-80 729 0s480 40 729-80v289H-9z"/><path class="m3" d="M-9 390c300-80 520-10 809 0s460-50 649-100v219H-9z"/><path class="m4" d="M-9 460c400-50 900 20 1458-40v89H-9z"/></svg>'

def pagina(x):
    r = x['r']; links = ['#inicio', '#painel', '#ilha', '#instalar', '#perguntas', G]
    nav = ''.join(f'<li><a href="{l}" aria-label="{n}"{" class=ini" if i == 0 else ""}>{svg(k) if k else chr(60) + "svg class=i viewBox=\"0 0 24 24\" aria-hidden=true></svg>"}<i class="marca"></i></a></li>' for i, (l, n, k) in enumerate(zip(links, x['nav'], [None, 'painel', 'ilha', 'baixar', 'duvida', 'codigo'])))
    disp = ''.join(f'<button type="button" data-aviso="{k}">{svg(k)}{n}</button>' for k, n in zip(['musica', 'volume', 'carregador', 'timer'], x['ib']))
    mais = ''.join(f'<div>{svg(k)}<dt>{a}</dt><dd>{b}</dd></div>\n' for k, a, b in x['mais'])
    ps = ''.join(f'<li><h3>{a}</h3><p>{b}</p></li>\n' for a, b in x['ps'])
    fq = ''.join(f'<details{" open" if i == 0 else ""}><summary>{a}</summary><p>{b}</p></details>\n' for i, (a, b) in enumerate(x['fq']))
    ld = json.dumps({"@context": "https://schema.org", "@type": "SoftwareApplication", "name": "BarIsland", "operatingSystem": "Windows 11", "applicationCategory": "UtilitiesApplication", "description": x['d'], "offers": {"@type": "Offer", "price": "0", "priceCurrency": "BRL"}, "url": x['url'], "downloadUrl": Z, "image": B + "imagens/capa.png"}, ensure_ascii=False)
    a = x['av']
    outra = f'<a href="{x["outra"]}" hreflang="{x["outraL"]}" lang="{x["outraL"]}" aria-label="{x["outraT"]}" title="{x["outraT"]}">{x["outraL"][:2].upper()}</a>'
    esta = f'<span aria-current="true">{x["lang"][:2].upper()}</span>'
    siglas = esta + outra if x['lang'] == 'pt-BR' else outra + esta # PT sempre primeiro
    return f'''<!DOCTYPE html>
<html lang="{x['lang']}">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>{x['t']}</title>
<meta name="description" content="{x['d']}">
<link rel="canonical" href="{x['url']}">
<link rel="alternate" hreflang="pt-BR" href="{B}">
<link rel="alternate" hreflang="en" href="{B}en/">
<link rel="alternate" hreflang="x-default" href="{B}en/">
<meta property="og:type" content="website">
<meta property="og:title" content="{x['og']}">
<meta property="og:description" content="{x['d']}">
<meta property="og:image" content="{B}imagens/capa.png">
<meta property="og:url" content="{x['url']}">
<meta name="twitter:card" content="summary_large_image">
<meta name="theme-color" content="#07080e">
<link rel="icon" href="{r}codigo/icone.ico">
<link rel="stylesheet" href="{r}{versao('site.css')}">
<script type="application/ld+json">{ld}</script>
</head>
<body data-borda="baixo">
<div class="ilha"><button class="mini vivo" type="button" aria-label="{x['ilhaL']}" aria-expanded="false"><i class="capa"></i><span></span><i class="ondas"><i></i><i></i><i></i><i></i></i></button>
<div class="aviso-i" role="status" data-musica="{a[0]}" data-artista="{a[1]}" data-carregando="{a[2]}" data-timer="{a[3]}"></div>
<div class="cheia"><i class="capa"></i><div><b>{x['nada']}</b><span>{x['art']}</span></div><div class="tempo"><button id="tocar" type="button" data-pausar="{x['pau']}" data-tocar="{x['toc']}"><svg viewBox="0 0 16 16" aria-hidden="true"><path d=""/></svg></button><i class="trilho"><i style="width:38%"></i></i></div></div></div>
<main>
<header class="faixa topo" id="inicio">{morros()}
<div class="meio"><div class="lingua">{siglas}</div>
<div class="abre"><h1>{x['h1']}</h1><section><p>{x['lead']}</p><div><a class="bt" href="{Z}">{x['baixar']}</a><small>{x['req']}</small></div></section></div>
<p class="dica">{x['dica']}</p>
<div class="painel" id="painel" role="group" aria-label="{x['painelL']}"><nav class="menu" aria-label="{x['menuL']}"><b>BarIsland</b></nav><div class="pagina"><noscript><img src="{r}imagens/painel.png" width="1328" height="933" alt="{x['semjs']}"></noscript></div></div>
</div></header>
<section class="faixa" id="ilha"><div class="meio par"><div><h2>{x['it']}</h2><p>{x['ip']}</p><div class="disparos">{disp}</div></div><div class="palco"><img src="{r}imagens/notch.png" width="870" height="450" loading="lazy" alt="{x['ialt']}"></div></div></section>
<section class="faixa" style="padding-top:0"><div class="meio"><h2>{x['mt']}</h2><dl class="lista">{mais}</dl></div></section>
<section class="faixa instalar" id="instalar"><div class="meio"><h2>{x['st']}</h2><ol class="passos">{ps}</ol>
<div class="azul"><svg class="i" viewBox="0 0 24 24" aria-hidden="true"><path d="M12 3l8 3v6c0 5-3.500 8-8 9-4.500-1-8-4-8-9V6zM12 8v5M12 16h.01"/></svg><div><h3>{x['avt']}</h3><p>{x['avp']}</p></div></div></div></section>
<section class="faixa" id="perguntas"><div class="meio duvidas"><h2>{x['ft']}</h2><div>{fq}</div></div></section>
</main>
<footer class="faixa fim">{morros()}<div class="meio"><h2>{x['fim']}</h2><a class="bt" href="{Z}">{x['baixar']}</a><a class="bt leve" href="{G}">{x['ver']}</a><p>{x['rod']}</p></div></footer>
<nav class="dock" aria-label="{x['navL']}"><div class="fundo"></div><div class="borda"></div><ul>{nav}<li class="hora"><b></b><span></span></li></ul></nav>
<script src="{r}{versao('site.js')}"></script>
</body>
</html>
'''
for arq, txt in [('index.html', pagina(PT)), ('en/index.html', pagina(EN)), ('sitemap.xml', f'<?xml version="1.0" encoding="UTF-8"?>\n<urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9">\n<url><loc>{B}</loc></url>\n<url><loc>{B}en/</loc></url>\n</urlset>\n')]:
    open(arq, 'w', encoding='utf-8', newline='\n').write(txt)
