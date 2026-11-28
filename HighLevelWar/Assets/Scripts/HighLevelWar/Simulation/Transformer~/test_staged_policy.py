"""Regression checks for the actor -> landing -> action masks used during training and play."""
import unittest

import torch
from torch import nn

from policy import PointPolicy, actions_at_cell, pick_command


class StagedPolicyTest(unittest.TestCase):
    def setUp(self):
        # A skill cast at 240 is available from the unit's actual square 20.
        rows = [(0, 0, 0), (1, 1, 1), (1, 2, 1), (1, 2, 2), (1, 1, 5), (2, 3, 1), (1, 4, 2)]
        self.batch = {"groups": 5,
                      "choices": torch.tensor([[(*row, 0, 0, 0) for row in rows]]),
                      "valid": torch.tensor([[True]*6 + [False]])}
        self.cells = self.batch["choices"][:,:,1]
        self.logits = torch.tensor([[2., 1., 3., 5., 99., 100., 200.]])
        self.model = PointPolicy(3, width=16, heads=2, layers=1)
        self.model.destination = nn.Linear(16, 1, bias=False)
        with torch.no_grad():
            self.model.destination.weight.zero_()
            self.model.destination.weight[0, 0] = 1
        self.features = torch.zeros(1, len(rows), 16)
        self.features[0, :, 0] = torch.tensor([0., 1., 2., 5., 3., 100., 200.])

    def test_movement_then_action(self):
        actions, landings = self.model.unit_scores(self.batch, self.logits, self.features, torch.tensor([1]))
        self.assertEqual(torch.where(landings[0] > -1e8)[0].tolist(), [1, 2])
        self.assertEqual(landings.argmax(1).item(), 2)
        self.assertEqual(pick_command(actions, landings, self.cells).item(), 3)
        # At the actual origin, cast the high-valued skill on 240. The old joint decoder also picks it.
        self.assertEqual(actions_at_cell(actions, self.cells, torch.tensor([1])).argmax(1).item(), 4)
        self.assertEqual(self.cells[0, 4].item(), 1)

    def test_single_options_and_end_turn(self):
        for actor, row in [(0, 0), (2, 5)]:
            actions, landings = self.model.unit_scores(self.batch, self.logits, self.features,
                                                     torch.tensor([actor]))
            self.assertEqual((landings > -1e8).sum().item(), 1)
            self.assertEqual(pick_command(actions, landings, self.cells).item(), row)


if __name__ == "__main__":
    unittest.main()
