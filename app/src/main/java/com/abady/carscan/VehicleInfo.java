package com.abady.carscan;

public class VehicleInfo {
    public String vin;
    public String make = "";       // الاسم بالإنجليزية
    public String makeAr = "";     // الاسم بالعربية
    public String model = "";
    public String trim = "";
    public int year;
    public String country = "";
    public String body = "sedan";  // sedan / suv / pickup / hatch / van
    public String engine = "";
    public String fuel = "";
    public String source = "";     // "offline" أو "online"

    public boolean validVin() {
        return vin != null && vin.matches("[A-HJ-NPR-Z0-9]{17}");
    }

    public String title() {
        StringBuilder sb = new StringBuilder();
        if (!makeAr.isEmpty()) sb.append(makeAr);
        else if (!make.isEmpty()) sb.append(make);
        else sb.append("سيارة غير معروفة");
        if (!model.isEmpty()) sb.append(" ").append(model);
        if (year > 0) sb.append(" ").append(year);
        return sb.toString();
    }

    public String bodyAr() {
        switch (body) {
            case "suv": return "دفع رباعي / SUV";
            case "pickup": return "بيك أب (غمارة)";
            case "hatch": return "هاتشباك";
            case "van": return "فان / عائلية";
            default: return "سيدان";
        }
    }
}
