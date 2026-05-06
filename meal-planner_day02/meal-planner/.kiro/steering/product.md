---
inclusion: always
---

# Product Steering — Recipe & Meal Planner

Helps users plan a 7-day meal in under 30 seconds, respecting dietary constraints, a budget cap, and what's already in their pantry. Outputs a meal plan and a shopping list (CSV).

## Glossary (terms Kiro must use precisely)
- **Constraint** — a rule that filters or scores candidate recipes for a Plan (vegan, no-nuts, budget, pantry-aware). Composable; lives in the domain layer.
- **Plan** — an ordered set of Recipe slots over a date range (e.g. 7 days × 3 meals), produced by applying Constraints to the Recipe catalogue.
- **Pantry** — ingredients the user currently has on hand. Drives pantry-aware Constraints and the shopping-list export (Plan ingredients minus Pantry).

## Personas
- Asha — vegetarian, weekly planning under ₹2,500.
- Ravi — multiple dietary constraints; needs strict rejection of unsafe recipes.
- Priya — new cook; avoid duplicate purchases.
