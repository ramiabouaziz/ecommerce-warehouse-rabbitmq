"""Synchronize only photo paths/alt text in the existing fresh-install fixtures.

Does not execute SQL or connect to any database.
"""
import json
from pathlib import Path

root = Path(__file__).resolve().parents[1]
photos = json.loads((root / 'Database/ProductPhotoManifest.json').read_text(encoding='utf-8'))['products']
for relative in ['Database/CatalogSeed.json', 'Database/OnlineStore_Schema_and_Seed.sql', 'src/Client.Web/Data/Migrations/Sql/SeedV1.sql']:
    path = root / relative
    text = path.read_bytes().decode('utf-8')
    for photo in photos:
        for suffix in ['', '-detail']:
            text = text.replace('/assets/products/'+photo['slug']+suffix+'.svg', '/assets/products/'+photo['slug']+suffix+'.webp')
        if path.suffix == '.sql':
            for old, new in [(photo['name']+' product illustration', photo['altText']), (photo['name']+' detail illustration', photo['detailAltText'])]:
                text = text.replace("N'"+old.replace("'","''")+"'", "N'"+new.replace("'","''")+"'")
    path.write_bytes(text.encode('utf-8'))
    print(relative)
