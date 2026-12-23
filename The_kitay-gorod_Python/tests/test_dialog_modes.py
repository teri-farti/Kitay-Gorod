import json
from pathlib import Path
import sys
import unittest

backend = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(backend))

import app
import dialogs
import dialogs_school


class DialogModes(unittest.TestCase):
    def test_unity_fallback_matches_python(self):
        resources = backend.parent / "The_kitay-gorod" / "Assets" / "_Project" / "Resources"
        for mode, source in (("orig", dialogs), ("school", dialogs_school)):
            cached = (resources / f"Dialogs_{mode}.json").read_text(encoding="utf-8")
            self.assertEqual(json.loads(cached), source.get_dialogs())

    def test_switch_without_regenerating_district(self):
        routes = app.CURRENT_ROUTES
        with app.app.test_client() as client:
            self.assertEqual(client.get("/dialogs").get_json(), dialogs_school.get_dialogs())
            for mode, source in (("orig", dialogs), ("school", dialogs_school)):
                pack = client.get("/dialogs", query_string={"mode": mode}).get_json()
                self.assertEqual(pack, source.get_dialogs())
                for npc, kind in (("curator", "ask"), ("curator", "busy"),
                                  ("bartender", "greet"), ("bartender", "talk"), ("client", "greet")):
                    line = client.get("/dialog", query_string={
                        "mode": mode, "npc": npc, "kind": kind}).get_json()
                    self.assertIn(line["ru"], pack[npc][kind + "Ru"])
                    self.assertIn(line["en"], pack[npc][kind + "En"])
        self.assertIs(app.CURRENT_ROUTES, routes)
