"""Download reviewed, freely licensed Unsplash photographs; create local WebP assets.

Requires Pillow. No AI, background replacement, recoloring, or product synthesis.
The second gallery view is a documented crop of the SAME source photograph.
"""
import concurrent.futures
import hashlib
import html
import json
import os
from pathlib import Path
import sys
import tempfile
import time
import urllib.error
import urllib.request

sys.path.insert(0, str(Path(tempfile.gettempdir()) / 'nova-photo-tools'))
from PIL import Image, ImageOps, ImageDraw

ROOT = Path(__file__).resolve().parents[1]
CACHE = Path(tempfile.gettempdir()) / 'nova-photo-sources'
CACHE.mkdir(exist_ok=True)

def fetch(url):
    request = urllib.request.Request(url, headers={'User-Agent': 'NOVA-photo-import/1.0 (educational catalogue; source attribution preserved)'})
    for attempt in range(4):
        try:
            with urllib.request.urlopen(request, timeout=45) as response:
                return response.read()
        except urllib.error.HTTPError as error:
            if error.code not in (429, 502, 503) or attempt == 3:
                raise
            time.sleep(min(60, int(error.headers.get('Retry-After', 10 * (attempt + 1)))))

def download_candidate(item):
    target = CACHE / (str(item['sku']) + '.jpg')
    url = item['imageUrl']
    if 'images.unsplash.com' in url:
        url = url.split('?')[0] + '?fm=jpg&w=1600&fit=max&q=88'
    url_record = target.with_suffix('.url')
    if not target.exists() or not url_record.exists() or url_record.read_text() != url:
        target.write_bytes(fetch(url))
        url_record.write_text(url)
    with Image.open(target) as photo:
        photo.verify()
    return item['sku']

def contact_sheets(items):
    products = json.loads((ROOT / 'Database/CatalogSeed.json').read_text(encoding='utf-8'))['products']
    names = {int(p['Sku'].split('-')[1]): p['Name'] for p in products}
    for start in range(0, len(items), 12):
        sheet = Image.new('RGB', (1200, 1005), '#eeeeea')
        draw = ImageDraw.Draw(sheet)
        for index, item in enumerate(items[start:start+12]):
            photo = ImageOps.exif_transpose(Image.open(CACHE / (str(item['sku']) + '.jpg'))).convert('RGB')
            thumb = ImageOps.contain(photo, (284, 288))
            x, y = (index % 4) * 300, (index // 4) * 335
            sheet.paste(thumb, (x+(300-thumb.width)//2,y+8+(288-thumb.height)//2))
            draw.text((x+8,y+302), str(item['sku'])+' '+names[item['sku']], fill='#111111')
        sheet.save(CACHE / ('review-'+str(start//12+1)+'.jpg'), quality=90)

def finalize():
    """Build local derivatives only; this command never opens the database."""
    sources = json.loads((ROOT / 'Database/ProductPhotoSources.json').read_text(encoding='utf-8'))
    products = json.loads((ROOT / 'Database/CatalogSeed.json').read_text(encoding='utf-8'))['products']
    choices = json.loads((ROOT / 'Database/ProductPhotoSelection.json').read_text(encoding='utf-8'))
    output = ROOT / 'src/Client.Web/wwwroot/assets/products'
    manifest = {'description': 'Representative real photographs of fictional NOVA demonstration goods. Detail images are crops of the same photograph, not additional angles.', 'products': []}
    for source in sources:
        product = next(p for p in products if p['Sku'] == f"NV-{source['sku']:04}")
        choice = choices[str(source['sku'])]
        original = ImageOps.exif_transpose(Image.open(CACHE / f"{source['sku']}.jpg")).convert('RGB')
        crop = choice.get('mainCrop', [0, 0, 1, 1])
        main = original.crop(tuple(round(v * (original.width if i % 2 == 0 else original.height)) for i, v in enumerate(crop)))
        detail = main.crop((round(main.width*.12), round(main.height*.12), round(main.width*.88), round(main.height*.88)))
        entry = dict(source, productId=product['Id'], sku=product['Sku'], slug=product['Slug'], name=product['Name'],
                     mainPath=f"/assets/products/{product['Slug']}.webp", detailPath=f"/assets/products/{product['Slug']}-detail.webp",
                     altText=choice['subject']+' — representative photograph', detailAltText=choice['subject']+' — detail crop of the same photograph',
                     substitution=choice['note'], mainCrop=crop,
                     modifications='Subject framing crop, EXIF orientation, resize, white square padding, WebP compression. Second image: closer crop of the same source photograph. No AI generation or product recolouring.',
                     sourceSHA256=hashlib.sha256((CACHE / f"{source['sku']}.jpg").read_bytes()).hexdigest())
        for kind, photo in [('main',main), ('detail',detail)]:
            canvas = Image.new('RGB', (960,960), 'white')
            fitted = ImageOps.contain(photo, (912,912), Image.Resampling.LANCZOS)
            canvas.paste(fitted, ((960-fitted.width)//2,(960-fitted.height)//2))
            path = output / Path(entry[kind+'Path']).name
            canvas.save(path, format='WEBP', quality=82, method=6)
            entry[kind+'Bytes'] = path.stat().st_size
            entry[kind+'SHA256'] = hashlib.sha256(path.read_bytes()).hexdigest()
        assert len(entry['detailAltText']) <= 200
        manifest['products'].append(entry)
    (ROOT / 'Database/ProductPhotoManifest.json').write_text(json.dumps(manifest, ensure_ascii=False, indent=2)+'\n', encoding='utf-8')
    credits = ['<!doctype html><html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Product photo credits · NOVA</title><style>body{font:16px/1.65 system-ui,sans-serif;color:#26352b;background:#fafaf7;max-width:980px;margin:auto;padding:32px}a{color:#355c40}article{padding:24px 0;border-top:1px solid #ddd;display:flow-root}img{width:140px;height:140px;object-fit:contain;float:left;margin:0 24px 16px 0;background:white}h2{font-size:20px}small{display:block} @media(max-width:520px){img{float:none;width:180px;height:180px}}</style></head><body><a href="/">← NOVA</a><h1>Product photography &amp; credits</h1><p>NOVA is an academic demonstration store with fictional goods. These real photographs represent each product category; they are not photographs of NOVA inventory. Models, colours, materials, capacity and features may differ from the fictional description. Props are not included and no photographer or brand endorses NOVA.</p><p>Each gallery contains a main photo and a closer crop of that same photo, not a second angle. Changes: framing crops, resizing, white square padding and WebP compression. No AI generation or recolouring. Each CC BY-SA photograph and its modified derivatives remains licensed under the exact CC BY-SA license linked below; that license applies to those images, not to the store code.</p>']
    for p in manifest['products']:
        e = lambda key: html.escape(str(p[key]), quote=True)
        credits.append(f'<article id="{e("sku")}"><img src="{e("mainPath")}" alt="{e("altText")}" width="140" height="140" loading="lazy"><h2>{e("sku")} · {e("name")}</h2><p>{e("substitution")}</p><p>Photo © {e("photographer")} · <a href="{e("sourcePage")}">Original photograph</a> · <a href="{e("licenseUrl")}">{e("license")}</a></p><small>Local derivatives: <a href="{e("mainPath")}">main photo</a> and <a href="{e("detailPath")}">detail crop</a>.</small></article>')
    credits.append('</body></html>')
    (output / 'photo-credits.html').write_text('\n'.join(credits)+'\n',encoding='utf-8')
    # Review the actual optimized files, including the deliberate subject crops.
    for start in range(0,36,12):
        sheet = Image.new('RGB',(1200,1005),'#eeeeea'); draw = ImageDraw.Draw(sheet)
        for index,p in enumerate(manifest['products'][start:start+12]):
            thumb = Image.open(output / Path(p['mainPath']).name).resize((288,288))
            x,y = (index%4)*300,(index//4)*335
            sheet.paste(thumb,(x+6,y+6)); draw.text((x+6,y+302),p['sku']+' '+p['name'],fill='#111111')
        sheet.save(CACHE / f'final-{start//12+1}.jpg',quality=90)
    sizes = [p[k+'Bytes'] for p in manifest['products'] for k in ('main','detail')]
    print(json.dumps({'products':len(manifest['products']),'images':len(sizes),'totalBytes':sum(sizes),'largestBytes':max(sizes),'dimensions':'960x960'}))

if __name__ == '__main__' and len(sys.argv) > 1 and sys.argv[1] == 'finalize':
    finalize()
elif __name__ == '__main__' and len(sys.argv) > 1 and sys.argv[1] == 'review':
    items = json.loads((ROOT / 'Database/ProductPhotoSources.json').read_text(encoding='utf-8'))
    successful = []
    with concurrent.futures.ThreadPoolExecutor(max_workers=2) as pool:
        tasks = {pool.submit(download_candidate, item): item for item in items}
        for task in concurrent.futures.as_completed(tasks):
            item = tasks[task]
            try:
                print('Downloaded', task.result(), flush=True)
                successful.append(item)
            except Exception as error:
                print('FAILED', item['sku'], str(error), flush=True)
    contact_sheets(sorted(successful, key=lambda item: item['sku']))
    if len(successful) != len(items):
        raise SystemExit('Some downloads failed. Resolve those failures before finalizing.')
elif __name__ == '__main__':
    raise SystemExit('Usage: python scripts/prepare_product_photos.py review|finalize (requires Pillow)')
