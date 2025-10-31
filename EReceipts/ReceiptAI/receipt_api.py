from fastapi import FastAPI
import joblib
from pydantic import BaseModel

app = FastAPI()

# Load the saved model and vectorizer
model = joblib.load("model.pkl")
vectorizer = joblib.load("vectorizer.pkl")

# Define input format
class ReceiptItem(BaseModel):
    text: str

@app.post("/predict")
def predict_category(item: ReceiptItem):
    X = vectorizer.transform([item.text])
    prediction = model.predict(X)
    return {"category": prediction[0]}

