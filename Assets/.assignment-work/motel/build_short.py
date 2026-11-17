from pathlib import Path
from xml.sax.saxutils import escape
from reportlab.platypus import SimpleDocTemplate, Paragraph, Spacer, Table, TableStyle, PageBreak
from reportlab.lib.styles import getSampleStyleSheet, ParagraphStyle
from reportlab.lib.pagesizes import landscape, letter
from reportlab.lib import colors
from pypdf import PdfReader

root=Path(__file__).parent
out=root/'Just_Add_Content_Two_Pages.pdf'
s=getSampleStyleSheet()
s.add(ParagraphStyle(name='TitleA',fontName='Helvetica-Bold',fontSize=20,leading=24,spaceAfter=14))
s.add(ParagraphStyle(name='BodyA',fontName='Helvetica',fontSize=11,leading=16,spaceAfter=12))
s.add(ParagraphStyle(name='CellA',fontName='Helvetica',fontSize=8.5,leading=10.5))
s.add(ParagraphStyle(name='HeaderA',fontName='Helvetica-Bold',fontSize=8.5,leading=10.5,textColor=colors.white))
def p(t,sty='BodyA'):return Paragraph(escape(str(t)),s[sty])
story=[p('Just Add Content: Motel Machines','TitleA'),p('Sebastian Quintanilla'),p('Artist cover letter','TitleA')]
for t in [
'Hi,',
'Motel Machines is a small tower-offense game set in an abandoned 1960s motel. The player draws routes to guide a maintenance robot through the courtyard and fight hostile machines. Enemies lose health when hit, briefly show a health bar, and play a short death animation before fading away. Defeating them sends Gold and XP icons toward the counters on the screen.',
'I want the art to look realistic but slightly stylized. Use worn wood, cream metal, faded turquoise and rusty details. The motel should feel quiet and creepy, with warm sunset lighting and strange machines made from old electronics. The two enemy designs are a tall TV robot with long arms and a small rotary-phone robot that moves on cords. Their different shapes should make them easy to recognize.',
'Keep the board simple so players can clearly see their units, routes and incoming projectiles. Attacks need visible sparks, and rewards should stand out from the background. Please make the High-priority assets first. We can reuse the same models for multiple units instead of making every enemy different.',
'Thanks,\nSebastian Quintanilla'
]:story.append(p(t))
story.append(Spacer(1,8))
story.append(p('Scope and file names','BodyA'))
story.append(p('This concept applies the motel theme to the supplied Sample Design Doc. The list covers one small playable board. Optional armor and environmental damage are not included. Each row is one distinct asset; quantity means unique designs, not repeated placements. Use mm_category_name_01.ext, with FBX for models and PNG for 2D art. Deliver editable source files too. High = prototype essentials; Medium = visual polish.','BodyA'))
story.append(PageBreak())
story.append(p('Art asset list','TitleA'))
rows=[
['Motel courtyard','mm_env_motel_01.fbx','One small board with cream motel walls, doors, a tiled roof and an empty pool.','3D environment','None','High'],
['Player robot','mm_unit_player_01.fbx','Short cream maintenance robot with a turquoise body panel and a brass blaster arm.','3D player unit','Idle, move, fire','High'],
['TV enemy','mm_enemy_tv_01.fbx','Tall wood-paneled TV head, tape-deck chest and long metal arms; slow and heavy.','3D enemy','Idle, walk, attack, hit, death','High'],
['Phone enemy','mm_enemy_phone_01.fbx','Small black rotary phone with four coiled-cord legs; low, quick silhouette.','3D enemy','Idle, scuttle, attack, hit, death','High'],
['Shared materials','mm_tex_surfaces_01.png','One atlas of cream enamel, dark wood, turquoise tile and rusty metal for the models.','2D texture atlas','None','High'],
['Player shot','mm_fx_player_01.png','Small cyan bolt with a bright center, clearly different from enemy fire.','Projectile sprite','Travel loop','High'],
['Enemy shot','mm_fx_enemy_01.png','Amber electrical bolt with a short tail; remains visible after its shooter dies.','Projectile sprite','Travel loop','High'],
['Hit sparks','mm_fx_hit_01.png','Small yellow-white spark burst that clearly shows when an enemy takes damage.','VFX sprite sheet','Brief impact burst','High'],
['Death effect','mm_fx_death_01.png','Small smoke puff and dying sparks used with a death pose lasting under one second; model fades out.','VFX sprite sheet','Burst and fade','High'],
['Enemy health bar','mm_ui_health_01.png','Thin red fill inside a dark frame above an enemy; appears on damage, then quickly fades.','UI graphic','Fill shrinks; fade out','High'],
['Gold reward','mm_ui_gold_01.png','Bright gold coin stamped with a motel star; use the same icon in the HUD counter.','UI icon','Fly from enemy to HUD','High'],
['XP reward','mm_ui_xp_01.png','Turquoise diamond with white XP lettering; visually distinct from the Gold coin.','UI icon','Fly from enemy to HUD','High'],
['Reward sparkle','mm_fx_reward_01.png','Brief cream star-shaped sparkle that highlights rewards when an enemy is defeated.','VFX sprite sheet','Short sparkle burst','Medium'],
['HUD panel','mm_ui_hud_01.png','Simple charcoal panel with spaces for Gold and XP icons and editable number counters.','UI graphic','None','High'],
['Route marker','mm_ui_route_01.png','Cream arrow segment that repeats along the line the player draws across the board.','2D route graphic','Reveal along path','High'],
['Menu panel','mm_ui_menu_01.png','Cream panel with a red motel-style border, reused for title, pause and end screens.','UI graphic','None','Medium'],
['Menu button','mm_ui_button_01.png','One rounded turquoise button with normal, highlighted and pressed states; text added in game.','UI state sheet','State changes','Medium']
]
heads=['Name (1 each)','Filename','Description','Asset type','Animations / states','Priority']
data=[[p(h,'HeaderA') for h in heads]]+[[p(x,'CellA') for x in r] for r in rows]
t=Table(data,colWidths=[87,137,247,78,114,53],repeatRows=1)
t.setStyle(TableStyle([('BACKGROUND',(0,0),(-1,0),colors.HexColor('#514532')),('VALIGN',(0,0),(-1,-1),'TOP'),('ROWBACKGROUNDS',(0,1),(-1,-1),[colors.white,colors.HexColor('#F3F0E8')]),('LEFTPADDING',(0,0),(-1,-1),5),('RIGHTPADDING',(0,0),(-1,-1),5),('TOPPADDING',(0,0),(-1,-1),3),('BOTTOMPADDING',(0,0),(-1,-1),3)]))
story.append(t)
def foot(c,d):
 c.setFont('Helvetica',8);c.setFillColor(colors.HexColor('#777777'));c.drawString(38,18,'JUST ADD CONTENT  |  SEBASTIAN QUINTANILLA');c.drawRightString(754,18,str(d.page))
SimpleDocTemplate(str(out),pagesize=landscape(letter),leftMargin=38,rightMargin=38,topMargin=28,bottomMargin=32,title='Just Add Content - Motel Machines',author='Sebastian Quintanilla').build(story,onFirstPage=foot,onLaterPages=foot)
r=PdfReader(out); print('Pages:',len(r.pages));assert len(r.pages)==2

