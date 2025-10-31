import os
import joblib
from sklearn.feature_extraction.text import TfidfVectorizer
from sklearn.naive_bayes import MultinomialNB

#  Expanded Training Data
documents = [
    # --- Groceries ---
    "Woolworths groceries shopping list milk eggs bread rice",
    "Coles supermarket bill total groceries fruit vegetables",
    "ALDI receipt detergent and apples cheese cereal",
    "IGA supermarket receipt total 45 dollars groceries",
    "Grocery purchase from Coles milk and chocolate",

    # --- Food ---
    "Dominos pizza online order pepperoni large pizza",
    "Uber Eats order KFC chicken burger combo meal",
    "Subway sandwich takeaway meal",
    "McDonalds drive thru burger fries coke",
    "KFC receipt 3 piece meal takeaway food",

    # --- Fuel ---
    "Shell petrol station fuel purchase 50 dollars unleaded",
    "BP petrol diesel full tank receipt",
    "Caltex fuel refill for car petrol 40 litres",
    "Ampol petrol station transaction fuel purchase",
    "Mobil gas refill station petrol card payment",

    # --- Transport ---
    "Uber ride to Melbourne airport fare 35 dollars",
    "Taxi fare from city to docklands",
    "Bus myki recharge public transport payment",
    "Tram ticket myki top up 10 dollars",
    "Train travel card recharge for public transport",

    # --- Entertainment ---
    "Netflix subscription monthly payment",
    "Spotify premium subscription renewal",
    "Movie ticket at Village Cinemas",
    "Disney Plus subscription bill",
    "PlayStation online game purchase"
]

labels = [
    # 5 per category
    "Groceries", "Groceries", "Groceries", "Groceries", "Groceries",
    "Food", "Food", "Food", "Food", "Food",
    "Fuel", "Fuel", "Fuel", "Fuel", "Fuel",
    "Transport", "Transport", "Transport", "Transport", "Transport",
    "Entertainment", "Entertainment", "Entertainment", "Entertainment", "Entertainment"
]

#  Vectorize the text
vectorizer = TfidfVectorizer()
X = vectorizer.fit_transform(documents)

#  Train the model
model = MultinomialNB()
model.fit(X, labels)

#  Save model and vectorizer
base_path = os.path.dirname(__file__)
model_path = os.path.join(base_path, 'model.pkl')
vectorizer_path = os.path.join(base_path, 'vectorizer.pkl')

joblib.dump(model, model_path)
joblib.dump(vectorizer, vectorizer_path)

print(f" Model saved at: {model_path}")
print(f" Vectorizer saved at: {vectorizer_path}")

if __name__ == "__main__":
    print("model.py is running and training complete!")
