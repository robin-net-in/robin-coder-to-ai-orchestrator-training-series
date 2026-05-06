# Recipe & Meal Planner — PRD v1.0
Jan 2026 · Draft for review

---

## 1. Executive Summary
Helps users plan a 7-day meal in <30 seconds with:
- Dietary constraints
- Budget limits
- Pantry awareness

Outputs:
- Meal plan
- Shopping list (CSV)

---

## 2. Problem Statement
Users waste time planning meals manually.

Gaps in current tools:
- Recipe apps ≠ planners
- Calorie apps ignore budget
- No pantry integration

---

## 3. Personas

### Asha (Primary)
- Vegetarian
- Wants quick weekly planning under ₹2500

### Ravi
- Multiple dietary constraints
- Needs strict rejection of unsafe recipes

### Priya
- New cook
- Avoid buying duplicates

---

## 4. User Stories

### Onboarding
- Signup
- Set dietary constraints
- Set budget & calories

### Recipes
- Import from URL/HTML
- Tag, filter, favourite

### Plan
- Generate 7-day plan (<2s)
- Swap meals
- Pin meals

### Pantry
- Track ingredients
- Maintain audit log

### Shopping
- Auto-generate list
- Export CSV

---

## 5. Functional Requirements

### Auth
- FR-001: Email + password sign-up (bcrypt hashed, min 12 chars)
- FR-002: JWT-based authentication (access + refresh tokens)
- FR-003: Password reset via secure email link

---

### Recipes
- FR-101: Import recipe from URL (auto extraction)
- FR-102: Import recipe from pasted HTML
- FR-103: Create recipe manually (form)
- FR-104: Edit recipe
- FR-105: Delete recipe
- FR-106: Mark recipe as favourite
- FR-107: Filter recipes by dietary tags
- FR-108: Reject malicious or prompt-injection inputs

---

### Planner
- FR-201: Generate 7-day meal plan in <2 seconds
- FR-202: Enforce hard dietary constraints (strict rejection)
- FR-203: Enforce calorie and budget limits
- FR-204: Allow meal pinning (fixed meals)
- FR-205: Swap individual meals without full regeneration
- FR-206: Prevent duplicate consecutive meals
- FR-207: Ensure variety across the weekly plan

---

### Pantry
- FR-301: Add pantry items (ingredient, quantity, unit)
- FR-302: Update pantry quantities
- FR-303: Remove pantry items
- FR-304: Maintain append-only audit log of pantry changes

---

### Shopping
- FR-401: Generate shopping list from meal plan
- FR-402: Subtract pantry items from required ingredients
- FR-403: Export shopping list to CSV
- FR-404: Mark items as purchased

---

## 6. Non-Functional Requirements

### Performance
- Plan generation: <2s
- Page load: <1s

### Security
- Auth required
- OWASP compliance
- No secrets in repo

### Accessibility
- WCAG AA
- Keyboard support

### Privacy
- Data export
- Account deletion

### Reliability
- 99.5% uptime
- Hourly backups

---

## 7. Success Metrics

### Adoption
- 1000 users (30 days)
- 60% activation

### Quality
- 0% constraint violations
- 95% plans within budget

### Engagement
- ≥1.5 plans/week per user

---

## 8. Release Plan

### M1  
- Auth + basic recipes

### M2  
- Planner engine

### M3  
- Pantry + shopping

### M4  
- Hardening + launch

---

## 9. Risks
- Recipe extraction accuracy
- Performance issues
- Prompt injection

Mitigations:
- CI validation
- Caching
- Sandbox execution

---

## 10. Open Questions
- Ratings in v1?
- Calorie cap model?
- Pantry auto-deduct?

---

## Appendix

### Core Data Model
- Recipe → Ingredients
- User → Profile
- Pantry → Items + Audit
- ShoppingList → Items

### API (v1)
| Method | Path | Purpose |
|-------|------|--------|
| POST | /auth/signup | Create account |
| GET | /api/recipes | List recipes |
| POST | /api/plans | Generate plan |
| GET | /api/shopping-lists/{id} | Get list |

---

## Final Note
This PRD is the **single source of truth** for product, engineering, and AI-assisted development.