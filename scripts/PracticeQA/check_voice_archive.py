"""Check the staged archive and voice isolation without reading any audio data."""
from hashlib import sha256
from pathlib import Path
import re
import subprocess

ROOT = Path(__file__).resolve().parents[2]
ARCHIVE = 'Design/PracticeDevelopment/Legacy/PracticeVoice'
ASSETS = 'New Unity Project/Assets/'
ORIGINAL = 'e2f90981ed20945caefac7f5c29ce1d33f1c1f814b40ee39518f451b883cd7b6'


def git(*args):
    return subprocess.check_output(['git', *args], cwd=ROOT).decode('utf-8')


def check():
    listing = git('ls-files', '--stage', '--', ARCHIVE, ARCHIVE + '.meta')
    entries = [(line.split('\t', 1)[1][len(ARCHIVE):], line.split()[1]) for line in listing.splitlines()]
    if len(entries) != 63 or sha256(repr(sorted(entries)).encode()).hexdigest() != ORIGINAL:
        raise ValueError('The original 31 WAVs and 32 Unity metadata files are not preserved in the index.')
    meta = [path for path, oid in entries if path.endswith('.meta')]
    ids = {re.search(r'^guid: ([a-f0-9]{32})\s*$', git('show', ':' + ARCHIVE + path), re.M)[1] for path in meta}
    if len(ids) != 32:
        raise ValueError('Duplicate or missing archive GUID')
    assets = git('ls-files', '--', ASSETS).lower().splitlines()
    blocked = ('/practicevoice/', '/pulsetempvoices/', '/pulsepreviewspeech/')
    if any(any(p in (name+'/') for p in blocked) for name in assets):
        raise ValueError('Legacy narration or temporary speech found in player project')
    scan = subprocess.run(['git', 'grep', '--cached', '-l', '-F', '-f', '-', '--', ASSETS],
                          cwd=ROOT, input='\n'.join(sorted(ids)), text=True, capture_output=True)
    if scan.returncode != 1:
        raise ValueError('Review project links to the archived identifiers or the Git search result.')
    print('PASS 63 original blobs, 32 distinct GUIDs, no staged player references or preview directories.')


if __name__ == '__main__':
    check()
